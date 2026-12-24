// One button of the paint panel (E to press): puts its palette colour into the tub for everyone. Place it anywhere under
// the tub's NetworkIdentity; which colour it is = paletteIndex.
using FriendSloppy.Features.Interact;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.PaintTub
{
    public class PaintColorButton : InteractableBase
    {
        [SerializeField] private PaintTub tub;
        [SerializeField] private int paletteIndex;
        [SerializeField] private float maxUseDistance = 5f; // server rejects a press from farther (meters)

        private const float PressDepth = 0.03f; // how far the button sinks when pressed (meters, local -z)
        private const float PressTime = 0.2f;   // seconds in and back out
        private const float Glow = 0.5f;        // share of its own colour a button emits

        private Vector3 _rest;
        private float _pressed = PressTime;

        public override bool ClicksOnPress => true;

        protected override void OnAwake()
        {
            _rest = transform.localPosition;
            if (tub == null || tub.Catalog == null || paletteIndex >= tub.Catalog.palette.Count)
            {
                gameObject.SetActive(false); // palette got shorter: rebuild the panel
                return;
            }

            var block = new MaterialPropertyBlock();
            Color color = tub.Catalog.palette[paletteIndex];
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            block.SetColor("_EmissionColor", color); // toon shader: stays readable on a shaded wall
            block.SetFloat("_EmissionStrength", Glow);
            if (TryGetComponent(out Renderer body)) body.SetPropertyBlock(block);
        }

        [Server]
        public override void ServerOnInteract(PlayerInteract playerInteract)
        {
            if (tub == null || !IsPlayerInRange(playerInteract, transform.position, maxUseDistance)) return;

            tub.ServerSetColor(paletteIndex);
            base.ServerOnInteract(playerInteract);
        }

        public override void RpcOnInteract(PlayerInteract playerInteract) => _pressed = 0f;

        private void Update()
        {
            if (_pressed >= PressTime) return;

            _pressed += Time.deltaTime;
            float depth = PressDepth * Mathf.Sin(Mathf.Clamp01(_pressed / PressTime) * Mathf.PI);
            transform.localPosition = _rest - transform.localRotation * Vector3.forward * depth;
        }
    }
}
