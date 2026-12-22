// Interact feature (optional visual): moves the player's hand bones to a pressed world object via PlayerInteract.OnWorldObjectInteracted.
// Delete this component to lose only the animation.
using DG.Tweening;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.Interact
{
    public class PlayerHandButtonAnimation : NetworkBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform[] handBones = new Transform[2];
        [SerializeField] private NetworkAnimator networkAnimator;

        [Header("Animation Settings")]
        [SerializeField] private float moveDuration = 0.1f;
        [SerializeField] private float pressDistance = 0.1f;
        [SerializeField] private Vector3 pressRotation;

        private Vector3[] _originalLocalPositions;
        private Vector3[] _originalLocalRotations;
        private PlayerInteract _interact;

        private void Awake()
        {
            _originalLocalPositions = new Vector3[handBones.Length];
            _originalLocalRotations = new Vector3[handBones.Length];

            for (int i = 0; i < handBones.Length; i++)
            {
                if (handBones[i] == null) continue;

                _originalLocalPositions[i] = handBones[i].localPosition;
                _originalLocalRotations[i] = handBones[i].localEulerAngles;
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!isLocalPlayer || !TryGetComponent(out _interact)) return;

            _interact.OnWorldObjectInteracted += PressButton;
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (_interact == null) return;

            _interact.OnWorldObjectInteracted -= PressButton;
            _interact = null;
        }

        public void PressButton(Transform buttonTransform)
        {
            if (handBones == null || handBones.Length == 0) return;
            if (!buttonTransform) return;

            int handIndex = Random.Range(0, handBones.Length);
            bool isRightHand = handIndex == 0;
            float sideSign = isRightHand ? 1f : -1f;

            Vector3 buttonPos = buttonTransform.position + buttonTransform.forward * pressDistance;
            Quaternion rotOffset = Quaternion.Euler(pressRotation.x, pressRotation.y * sideSign, pressRotation.z * sideSign);
            Quaternion buttonRot = buttonTransform.rotation * rotOffset;

            networkAnimator.SetTrigger(isRightHand ? "PressRight" : "PressLeft");
            HandBoneAnimation(handIndex, buttonPos, buttonRot);
            CmdPressButton(handIndex, buttonPos, buttonRot);
        }

        [Command]
        private void CmdPressButton(int handIndex, Vector3 buttonPos, Quaternion buttonRot) => RpcPressButton(handIndex, buttonPos, buttonRot);

        [ClientRpc]
        private void RpcPressButton(int handIndex, Vector3 buttonPos, Quaternion buttonRot)
        {
            if (isLocalPlayer) return;
            HandBoneAnimation(handIndex, buttonPos, buttonRot);
        }

        private void HandBoneAnimation(int handIndex, Vector3 buttonPos, Quaternion buttonRot)
        {
            Transform bone = handBones[handIndex];
            if (!bone) return;

            bone.DOKill(true);
            Sequence seq = DOTween.Sequence();
            seq.Append(bone.DOMove(buttonPos, moveDuration, false).SetEase(Ease.OutCirc));
            seq.Join(bone.DORotateQuaternion(buttonRot, moveDuration).SetEase(Ease.OutCirc));
            seq.Append(bone.DOLocalMove(_originalLocalPositions[handIndex], moveDuration, false).SetEase(Ease.InOutCirc));
            seq.Join(bone.DOLocalRotate(_originalLocalRotations[handIndex], moveDuration, RotateMode.Fast).SetEase(Ease.InOutCirc));
        }

        public void LocalResetHands()
        {
            for (int i = 0; i < handBones.Length; i++)
            {
                Transform bone = handBones[i];
                if (!bone) continue;

                bone.DOKill(false);
                bone.localPosition = _originalLocalPositions[i];
                bone.localEulerAngles = _originalLocalRotations[i];
            }
        }
    }
}
