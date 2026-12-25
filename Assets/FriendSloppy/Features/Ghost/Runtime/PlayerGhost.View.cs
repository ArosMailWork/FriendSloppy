// Ghost feature, what a ghost looks, sees and hears: the floating figure (on the other machines), and for the ghost itself the
// orbit camera, left / right mouse to change the watched player, ears at that player and the HUD text.
using System.Collections.Generic;
using FMODUnity;
using FriendSloppy.Audio;
using FriendSloppy.Input;
using FriendSloppy.PlayerFeatures;
using Mirror;
using TMPro;
using UnityEngine;

namespace FriendSloppy.Features.Ghost
{
    public partial class PlayerGhost
    {
        private const int PuffParticles = 24;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        [Header("Looks")]
        [Tooltip("See-through figure, without colliders, inactive in the prefab.")]
        [SerializeField] private Transform figure;
        [Tooltip("Figure parts painted in the player's colour.")]
        [SerializeField] private Renderer[] tintedFigure;
        [SerializeField] private ParticleSystem puff;
        [SerializeField] private TMP_Text hudText;

        private readonly List<uint> _living = new List<uint>();
        private IHandTint _tint;
        private MaterialPropertyBlock _block;

        // local ghost only
        private bool _listening;
        private uint _target;
        private float _yaw, _pitch, _nextSend;
        private Vector3 _eye;
        private StudioListener _cameraEars, _ghostEars;

        private void StartView()
        {
            _tint = GetComponent<IHandTint>();
            if (_tint != null) _tint.HandTintChanged += Tint;
        }

        private void StopView()
        {
            if (_tint != null) _tint.HandTintChanged -= Tint;
            _tint = null;
            StopWatching();
        }

        private void ShowGhost(bool ghost)
        {
            bool seenByOthers = ghost && !isLocalPlayer && isClient;
            if (figure)
            {
                figure.gameObject.SetActive(seenByOthers);
                if (seenByOthers) figure.SetPositionAndRotation(_freePos, Quaternion.Euler(0f, _viewYaw, 0f));
            }

            if (_voice) _voice.AnchorOverride = seenByOthers ? figure : null; // heard from the figure
            if (seenByOthers) Tint();

            if (!isLocalPlayer) return;
            if (ghost) StartWatching(); // the own figure stays hidden
            else StopWatching();
        }

        private void Tint()
        {
            if (_tint == null || !_tint.TryGetHandColor(out Color color)) return;

            color.a = settings.figureAlpha;
            _block ??= new MaterialPropertyBlock();
            _block.SetColor(BaseColorId, color);
            foreach (Renderer r in tintedFigure)
                if (r) r.SetPropertyBlock(_block);
        }

        private void PlayDeathEffect()
        {
            if (!isClient) return;

            if (puff)
            {
                puff.transform.position = _freePos; // world space particles: they stay when the body moves away
                puff.Emit(PuffParticles);
            }

            GameSfx.Play(GameSfx.RitualBurn, _freePos);
        }

        // ------------------------------------------------------------------ the ghost's own view

        private void StartWatching()
        {
            if (!_listening)
            {
                _listening = true;
                InputEvents.OnAimEvent += OnAim;
                InputEvents.OnUseItemEvent += OnNext;
                InputEvents.OnGrabEvent += OnPrevious;
            }

            _target = 0;
            _yaw = _viewYaw;
            _pitch = 0f;
            _eye = _freePos;
        }

        private void StopWatching()
        {
            if (hudText) hudText.enabled = false;
            if (_ghostEars) Destroy(_ghostEars.gameObject);
            if (_cameraEars) _cameraEars.enabled = true;
            _cameraEars = null;
            _ghostEars = null;

            if (!_listening) return;
            _listening = false;
            InputEvents.OnAimEvent -= OnAim;
            InputEvents.OnUseItemEvent -= OnNext;
            InputEvents.OnGrabEvent -= OnPrevious;
        }

        private void OnAim(Vector2 delta)
        {
            if (InputEvents.ActiveLayer != InputLayer.Default) return;

            float speed = settings.lookSensitivity * LookSettings.Sensitivity;
            float ySign = LookSettings.InvertY ? -1f : 1f;
            _yaw = Mathf.Repeat(_yaw + delta.x * speed, 360f);
            _pitch = Mathf.Clamp(_pitch - delta.y * speed * ySign, -settings.pitchLimit, settings.pitchLimit);
        }

        private void OnNext(bool pressed) => Step(pressed, 1);

        private void OnPrevious(bool pressed) => Step(pressed, -1);

        private void Step(bool pressed, int step)
        {
            if (pressed && InputEvents.ActiveLayer == InputLayer.Default) _target = PickTarget(step);
        }

        private uint PickTarget(int step)
        {
            _living.Clear();
            foreach (PlayerGhost other in All)
                if (other && !other._ghost && other != this) _living.Add(other.netId);
            _living.Sort();
            return GhostRules.Pick(_living, _target, step);
        }

        private void LateUpdate()
        {
            if (!_applied || !isClient) return;

            if (isLocalPlayer) Watch();
            else MoveFigure();
        }

        private void Watch()
        {
            _target = PickTarget(0);
            bool watching = TryLiving(_target, out PlayerGhost target);
            Quaternion look = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 ears = _eye;
            if (watching)
            {
                ears = target.Head.position;
                _eye = Clip(ears, ears + look * new Vector3(0f, 0f, -settings.cameraDistance) + Vector3.up * settings.cameraHeight);
            }

            Camera cam = _host.Context.ViewCamera;
            if (cam)
            {
                cam.transform.SetPositionAndRotation(_eye, look);
                MoveEars(cam, watching ? ears : _eye);
            }

            if (hudText)
            {
                hudText.enabled = true;
                string text = settings.deadText;
                if (watching) text += "\n" + string.Format(settings.watchingText, PlayerNames.Of(target.netIdentity) ?? "Player");
                if (hudText.text != text) hudText.text = text;
            }

            if (Time.time < _nextSend) return;
            _nextSend = Time.time + settings.viewSendInterval;
            CmdView(_target, _yaw, _pitch, _eye);
        }

        // The camera hangs behind the watched player, but a ghost hears from where that player is.
        private void MoveEars(Camera cam, Vector3 position)
        {
            if (!_ghostEars)
            {
                if (!cam.TryGetComponent(out _cameraEars)) return;
                _cameraEars.enabled = false;
                var ears = new GameObject("GhostEars");
                ears.transform.SetPositionAndRotation(position, cam.transform.rotation);
                _ghostEars = ears.AddComponent<StudioListener>();
            }

            _ghostEars.transform.SetPositionAndRotation(position, cam.transform.rotation);
        }

        [Command]
        private void CmdView(uint watched, float yaw, float pitch, Vector3 eye)
        {
            if (!_ghost || !IsFinite(yaw + pitch) || !IsFinite(eye.x + eye.y + eye.z)) return;

            _watched = TryLiving(watched, out _) ? watched : 0;
            _viewYaw = yaw;
            _viewPitch = Mathf.Clamp(pitch, -settings.pitchLimit, settings.pitchLimit);
            if (_watched == 0) _freePos = eye;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        // ------------------------------------------------------------------ the figure, on the other machines

        private void MoveFigure()
        {
            if (!figure) return;

            Vector3 goal = _freePos;
            if (TryLiving(_watched, out PlayerGhost target))
            {
                Vector3 offset = settings.figureOffset;
                if (netId % 2 == 0) offset.x = -offset.x; // two ghosts on one player do not overlap as easily
                Vector3 head = target.Head.position;
                goal = Clip(head, head + Quaternion.Euler(0f, _viewYaw, 0f) * offset);
            }

            float t = 1f - Mathf.Exp(-settings.figureFollow * Time.deltaTime);
            figure.SetPositionAndRotation(Vector3.Lerp(figure.position, goal, t),
                Quaternion.Slerp(figure.rotation, Quaternion.Euler(_viewPitch, _viewYaw, 0f), t));
        }

        // The farthest point towards `to` that does not pass through level geometry (players and props are ignored).
        private Vector3 Clip(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.001f) return to;

            Vector3 direction = way / length;
            int count = Physics.SphereCastNonAlloc(from, settings.probeRadius, direction, Hits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!Hits[i].collider.attachedRigidbody) length = Mathf.Min(length, Hits[i].distance);
            return from + direction * length;
        }
    }
}
