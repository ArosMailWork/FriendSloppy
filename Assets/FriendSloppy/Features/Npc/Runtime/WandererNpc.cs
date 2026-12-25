// Npc feature: the harmless wanderer. Walks or sometimes sprints to far random points with short pauses; panics and flees from hard
// impacts, staggers and the hunter's chases nearby, and always after getting up. Can be given to the ritual while down.
using FriendSloppy.PlayerFeatures;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Npc
{
    public class WandererNpc : NpcBody, ISacrificable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
        private static readonly int ColorId = Shader.PropertyToID("_Color");         // toon / built-in

        [Tooltip("Renderers painted with this wanderer's colour.")]
        [SerializeField] private Renderer[] tinted;

        [SyncVar(hook = nameof(OnColorChanged))] private int _color = -1;

        private static int _nextColor; // only for variety, any value is fine after a reload

        private bool _walking;
        private float _pauseUntil, _panicUntil;
        private Vector3 _threat;

        public override void OnStartServer()
        {
            _color = _nextColor++ % Mathf.Max(1, settings.wandererColors.Length);
            _walking = false;
            _pauseUntil = _panicUntil = 0f;
            base.OnStartServer();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Paint();
        }

        protected override void Think()
        {
            bool panic = Time.time < _panicUntil;
            if (_walking)
            {
                if (!Arrived) return;
                _walking = false;
                _pauseUntil = panic ? 0f : Time.time + Random.Range(settings.pauseMin, settings.pauseMax);
            }

            if (Time.time < _pauseUntil) return;
            if (!TryFarPoint(panic ? _threat : transform.position, settings.roamDistance, out Vector3 point)) return;

            bool sprint = panic || Random.value < settings.sprintChance;
            MoveTo(point, sprint ? settings.wanderSprintSpeed : settings.wanderSpeed);
            _walking = true;
        }

        protected override void Hear(Vector3 position, NoiseKind kind)
        {
            if (kind == NoiseKind.Stone || (position - transform.position).sqrMagnitude > settings.panicRadius * settings.panicRadius) return;

            bool calm = Time.time >= _panicUntil;
            _panicUntil = Time.time + settings.panicSeconds;
            _threat = position;
            if (!calm) return; // already running: keep the route
            _walking = false;
            _pauseUntil = 0f;
        }

        public bool CanBeSacrificed => IsStaggered && !IsHeld;
        public int SacrificeMana => settings.wandererSacrificeMana;

        [Server]
        public void ServerSacrifice()
        {
            // Let go of pending throw votes before the object disappears.
            foreach (IRoomResettable resettable in GetComponents<IRoomResettable>()) resettable.ServerOnRoomReset();
            NetworkServer.Destroy(gameObject);
        }

        protected override void OnGotUp()
        {
            _panicUntil = Time.time + settings.panicSeconds;
            _threat = transform.position;
            _walking = false;
            _pauseUntil = 0f;
        }

        private void OnColorChanged(int oldValue, int newValue) => Paint();

        private void Paint()
        {
            if (_color < 0 || _color >= settings.wandererColors.Length || tinted == null) return;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, settings.wandererColors[_color]);
            block.SetColor(ColorId, settings.wandererColors[_color]);
            foreach (Renderer r in tinted)
                if (r) r.SetPropertyBlock(block);
        }
    }
}
