// Npc feature: the heretic hunter. Patrol -> Suspicious (heard something) -> Chase (sees a player) -> Search -> Patrol. A catch
// staggers and handcuffs (ICuffable, if the player has it), then he rests. The visor colour shows the state on every copy.
using FriendSloppy.Audio;
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Npc
{
    public class HunterNpc : NpcBody, ITieRefuser
    {
        private const float ChaseNoiseInterval = 1f;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        [SerializeField] private Renderer[] visor;

        [SyncVar(hook = nameof(OnStateChanged))] private HunterState _state;

        public HunterState State => _state;

        private Vector3 _target;  // where he is heading: noise, last seen place or patrol point
        private bool _heard, _going, _looking;
        private float _stateEnd, _lastSeen, _restUntil, _nextChaseNoise;
        private int _lastPoint = -1;

        public override void OnStartServer()
        {
            _state = HunterState.Rest; // head start for the players
            _heard = _going = _looking = false;
            _restUntil = 0f;
            _attacker = null;
            _stateEnd = Time.time + settings.startDelaySeconds;
            base.OnStartServer();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Glow();
        }

        private Transform _attacker; // server

        protected override void Think()
        {
            PlayerFeatureHost seen = _state == HunterState.Rest ? null : Look();
            if (seen)
            {
                _target = seen.transform.position;
                _lastSeen = Time.time;
            }
            else if (_state == HunterState.Patrol || _state == HunterState.Suspicious || _state == HunterState.Search)
                ListenForRunners();

            HunterState next = NpcRules.Next(_state, seen, _heard, Arrived, Time.time >= _stateEnd, Time.time - _lastSeen,
                settings.loseSightSeconds);
            bool heard = _heard;
            _heard = false;
            if (next != _state || (next == HunterState.Suspicious && heard)) Enter(next);

            switch (_state)
            {
                case HunterState.Patrol: Patrol(); break;
                case HunterState.Chase: Chase(seen); break;
                case HunterState.Search: Search(); break;
            }
        }

        private void Enter(HunterState state)
        {
            if (state == HunterState.Chase && _state != HunterState.Chase) RpcSpotted();
            _state = state;
            _going = _looking = false;
            switch (state)
            {
                case HunterState.Suspicious:
                    _stateEnd = Time.time + settings.suspiciousSeconds;
                    MoveTo(_target, settings.suspiciousSpeed);
                    break;
                case HunterState.Search:
                    _stateEnd = Time.time + settings.suspiciousSeconds; // cap for the walk; restarts on arrival
                    MoveTo(_target, settings.suspiciousSpeed);
                    break;
                case HunterState.Rest:
                    _restUntil = _stateEnd = Time.time + settings.restSeconds;
                    Stop();
                    break;
            }
        }

        private void Patrol()
        {
            if (_going && !Arrived) return;

            var points = NpcPatrolPoint.All;
            if (points.Count > 1)
            {
                int next = Random.Range(0, points.Count - 1);
                if (next >= _lastPoint && _lastPoint >= 0) next++; // never the same point twice in a row
                _lastPoint = next % points.Count;
                _target = points[_lastPoint].transform.position;
            }
            else if (!TryFarPoint(transform.position, settings.roamDistance, out _target)) return;

            MoveTo(_target, settings.patrolSpeed);
            _going = true;
        }

        private void Chase(PlayerFeatureHost seen)
        {
            MoveTo(_target, settings.chaseSpeed);
            if (Time.time >= _nextChaseNoise)
            {
                _nextChaseNoise = Time.time + ChaseNoiseInterval;
                NpcNoise.ServerEmit(_target, NoiseKind.Chase); // bystanders panic
            }

            if (seen && NpcRules.CanCatch(transform.position, seen.transform.position, settings.catchReach, Time.time, _restUntil))
                Catch(seen);
        }

        private void Catch(PlayerFeatureHost player)
        {
            Vector3 away = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up).normalized;
            Vector3 knock = (away + Vector3.up * settings.catchKnockUp).normalized * settings.catchKnock;
            player.GetComponent<IStaggerable>()?.ServerStagger(knock, settings.catchStaggerSeconds);
            player.GetComponent<ICuffable>()?.ServerCuff();
            Enter(HunterState.Rest);
        }

        // Walks to the last seen place (path set by Enter), then turns around there for a while.
        private void Search()
        {
            if (_looking || !Arrived) return;
            _looking = true;
            _stateEnd = Time.time + settings.searchSeconds;
            Stop();
        }

        private void LateUpdate()
        {
            if (isServer && _looking && _state == HunterState.Search && CanTeleport)
                transform.Rotate(0f, settings.lookAroundSpeed * Time.deltaTime, 0f);
        }

        // ---- senses ----

        private PlayerFeatureHost Look()
        {
            bool chasing = _state == HunterState.Chase;
            Vector3 eye = transform.position + Vector3.up * settings.eyeHeight;
            PlayerFeatureHost best = null;
            float bestDistance = float.MaxValue;
            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
            {
                if (!TryPlayer(connection, out PlayerFeatureHost player)) continue;

                Transform head = player.Context != null ? player.Context.ViewPoint : null;
                if (!head) continue;
                bool crouched = player.TryGetComponent(out IBodyCrouch body) && body.CrouchDrop > 0.1f;
                float range = crouched ? settings.crouchViewRange : settings.viewRange;
                if (!NpcRules.InViewCone(eye, transform.forward, head.position, range, chasing ? 360f : settings.viewAngle)) continue;

                float distance = (head.position - eye).sqrMagnitude;
                if (distance >= bestDistance || !ClearLine(eye, head.position)) continue;
                best = player;
                bestDistance = distance;
            }

            return best;
        }

        // Players who are out of the game (cuffed, sacrificed) are left alone.
        private static bool TryPlayer(NetworkConnectionToClient connection, out PlayerFeatureHost player)
        {
            player = null;
            return connection.identity && connection.identity.TryGetComponent(out player)
                && PlayerActivity.CanAct(player.gameObject);
        }

        // Walls, furniture and props block the view; bodies (players, NPCs) do not.
        private static bool ClearLine(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            int count = Physics.RaycastNonAlloc(from, d.normalized, Hits, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Hits[i].collider.GetComponentInParent<IStaggerable>() == null) return false;
            return true;
        }

        private void ListenForRunners()
        {
            foreach (NetworkConnectionToClient connection in NetworkServer.connections.Values)
            {
                if (!TryPlayer(connection, out PlayerFeatureHost player) || !player.TryGetComponent(out IOwnerVelocity mover)) continue;

                Vector3 velocity = mover.OwnerVelocity;
                velocity.y = 0f;
                if (velocity.magnitude < settings.runningSpeed) continue;
                if ((player.transform.position - transform.position).sqrMagnitude > settings.hearRunRadius * settings.hearRunRadius) continue;

                _target = player.transform.position;
                _heard = true;
                return;
            }
        }

        protected override void Hear(Vector3 position, NoiseKind kind)
        {
            if (kind == NoiseKind.Chase || _state == HunterState.Chase || _state == HunterState.Rest) return;
            if ((position - transform.position).sqrMagnitude > settings.hearNoiseRadius * settings.hearNoiseRadius) return;

            _target = position;
            _heard = true;
        }

        public override float KnockoutSeconds => settings.hunterKnockSeconds;
        public string TieRefusal => "He cannot be tied";

        public override void ServerHitBy(Transform attacker) => _attacker = attacker;

        protected override void OnGotUp()
        {
            if (_attacker) // go for whoever hit him
            {
                _target = _attacker.position;
                _attacker = null;
                _lastSeen = Time.time;
                _restUntil = 0f;
                Enter(HunterState.Chase);
                return;
            }

            if (_state == HunterState.Rest) return;
            _target = transform.position;
            Enter(HunterState.Search);
        }

        // ---- cues (every copy) ----

        [ClientRpc]
        private void RpcSpotted() => GameSfx.Play(settings.spotSound, transform.position + Vector3.up * settings.eyeHeight);

        private void OnStateChanged(HunterState oldValue, HunterState newValue) => Glow();

        private void Glow()
        {
            if ((int)_state >= settings.visorColors.Length || visor == null) return;
            Color color = settings.visorColors[(int)_state];
            var block = new MaterialPropertyBlock();
            block.SetColor(EmissionId, color);
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            foreach (Renderer r in visor)
                if (r) r.SetPropertyBlock(block);
        }
    }
}
