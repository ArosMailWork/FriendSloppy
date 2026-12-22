using System;
using Mirror;
using UnityEngine;
using FriendSloppy.Input;

namespace FriendSloppy.Player
{
    public class PlayerHead : NetworkBehaviour
    {
        public bool isLocked;

        private Vector2 _lookInput;
        public Quaternion _targetRotation;
        public float _yaw, _pitch;

        private bool _invertX, _invertY;


        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!base.isLocalPlayer)
            {
                base.enabled = false;
                return;
            }
            InputEvents.OnAimEvent = (Action<Vector2>)Delegate.Combine(InputEvents.OnAimEvent, new Action<Vector2>(OnLook));
            //SettingItemBase.SettingsChanged += this.OnSettingChanged;
            //this.CacheInvertSettings();
        }
        public override void OnStopClient()
        {
            base.OnStopClient();
            if (!base.isLocalPlayer)
            {
                return;
            }
            InputEvents.OnAimEvent = (Action<Vector2>)Delegate.Remove(InputEvents.OnAimEvent, new Action<Vector2>(OnLook));
            //SettingItemBase.SettingsChanged -= this.OnSettingChanged;
        }

        private void CacheInvertSettings()
        {
            //this._invertX = this.GetInvertSetting("invertX");
            //this._invertY = this.GetInvertSetting("invertY");
        }

        private void RotateHead()
        {
            //float cameraLerp = _cs.cameraLerp;
            float cameraLerp = 0.1f;
            float t = 1f - Mathf.Exp(-cameraLerp * Time.deltaTime);
            base.transform.localRotation = Quaternion.Slerp(base.transform.localRotation, this._targetRotation, t);
        }

        public void SetRotation(float yaw, float pitch)
        {
            _yaw = Mathf.DeltaAngle(0f, yaw);
            _pitch = Mathf.Clamp(pitch, -89f, 89f);
            _targetRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        public void SetRotationFree(Quaternion rotation)
        {
            _targetRotation = rotation;
        }

        public Vector2 GetRotation()
        {
            return new Vector2(_yaw, _pitch);
        }

        private void OnLook(Vector2 input)
        {
            _lookInput = input;
        }
    }
}
