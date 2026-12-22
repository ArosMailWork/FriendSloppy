using FMOD.Studio;
using FMODUnity;
using Mirror;
using UnityEngine;
using STOP_MODE = FMOD.Studio.STOP_MODE;

namespace FriendSloppy.Audio
{
    public class SFXLoopComponent : NetworkBehaviour
    {
        [SerializeField] private EventReference eventReference;
        [SerializeField] private bool allowFadeout = true;

        public EventInstance loopInstance;

        private void OnDisable() => LoopSFX(false);

        [Command(requiresAuthority = false)]
        public void CmdLoopSFX(bool play) => RpcLoopSFX(play);

        [ClientRpc]
        public void RpcLoopSFX(bool play) => LoopSFX(play);

        public void LoopSFX(bool play)
        {
            if (eventReference.IsNull) return;

            if (play)
            {
                if (loopInstance.isValid())
                {
                    loopInstance.getPlaybackState(out PLAYBACK_STATE playbackState);
                    if (playbackState == PLAYBACK_STATE.PLAYING) return;
                }

                loopInstance = RuntimeManager.CreateInstance(eventReference);
                loopInstance.set3DAttributes(transform.position.To3DAttributes());
                RuntimeManager.AttachInstanceToGameObject(loopInstance, gameObject, true);
                loopInstance.start();
                return;
            }

            if (!loopInstance.isValid()) return;

            loopInstance.stop(allowFadeout ? STOP_MODE.ALLOWFADEOUT : STOP_MODE.IMMEDIATE);
            loopInstance.release();
        }

        public void ModulatePitch(float pitch) => loopInstance.setPitch(pitch);
    }
}
