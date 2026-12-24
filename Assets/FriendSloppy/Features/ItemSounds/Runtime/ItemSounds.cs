// ItemSounds: ONE component on an Item (HandItems) that gives it sounds, picked by name from the SoundLibrary (SoundId dropdowns).
// Triggers: impact (server-detected, intensity from speed), pickup / drop / throw, use press/release, held loop, state loop (SetStateLoop).
// Everything is optional: empty slot = silent. Extend: add a Slot enum value + a field, call ServerPlay(slot) from a server event.
// Do not combine with SFXPhysicsObject on the same item (both would play impact sounds).
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using FriendSloppy.Audio;
using FriendSloppy.Features.HandItems;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Features.ItemSounds
{
    /// <summary>One sound slot: which library sound plus optional fixed FMOD parameters.</summary>
    [System.Serializable]
    public class ItemSoundSlot
    {
        public SoundId sound;
        [Tooltip("Optional fixed FMOD parameters set on every play.")]
        public SFXParams[] parameters;
    }

    [RequireComponent(typeof(Item))]
    public class ItemSounds : NetworkBehaviour
    {
        private enum Slot : byte { Pickup, Drop, Throw, Impact }

        [Header("One-shots (server -> everyone)")]
        [SerializeField] private ItemSoundSlot pickup = new ItemSoundSlot();
        [SerializeField] private ItemSoundSlot drop = new ItemSoundSlot();
        [SerializeField] private ItemSoundSlot throwSound = new ItemSoundSlot();

        [Header("Use (holder presses / releases the use button)")]
        [SerializeField] private ItemSoundSlot usePress = new ItemSoundSlot();
        [SerializeField] private ItemSoundSlot useRelease = new ItemSoundSlot();

        [Header("Impact (collision)")]
        [SerializeField] private ItemSoundSlot impact = new ItemSoundSlot();
        [SerializeField] private float minVelocity = 2f;              // below this relative speed: silent
        [SerializeField] private float maxVelocity = 12f;             // at/above this speed intensity = 1
        [SerializeField] private float impactCooldown = 0.15f;        // seconds between impact sounds
        [SerializeField] private string intensityParameter = "Intensity"; // FMOD parameter that receives 0..1 (empty = not sent)

        [Header("Loops (follow the item, synced to late joiners)")]
        [SerializeField] private ItemSoundSlot heldLoop = new ItemSoundSlot(); // plays while the item is in a hand
        [SerializeField] private ItemSoundSlot stateLoop = new ItemSoundSlot(); // plays while SetStateLoop(true)

        private const float SpawnQuietTime = 0.3f; // ignore settling contacts right after spawn

        [SyncVar(hook = nameof(OnLoopFlagChanged))] private bool _heldLoopOn;
        [SyncVar(hook = nameof(OnLoopFlagChanged))] private bool _stateLoopOn;

        private Item _item;
        private float _nextImpactTime;
        private int _throwFrame = -1;
        private EventInstance _heldInstance;
        private EventInstance _stateInstance;
        private readonly HashSet<string> _warned = new HashSet<string>();

        public bool StateLoopOn => _stateLoopOn;
        /// <summary>True when the impact slot names a library sound (PropImpactSound then stays quiet).</summary>
        public bool HasImpactSound => enabled && !impact.sound.IsEmpty;

        private void Awake()
        {
            _item = GetComponent<Item>();
        }

        // ---- Public API ----

        /// <summary>Server: start/stop the state loop (e.g. a machine humming while switched on).</summary>
        [Server]
        public void SetStateLoop(bool on)
        {
            _stateLoopOn = on;
            if (isClient) RefreshLoops(); // host: SyncVar hook is not guaranteed on the server side
        }

        // ---- Wiring ----

        private void OnEnable()
        {
            _item.UseTriggered += OnUseTriggered;
            if (isClient) RefreshLoops();
        }

        private void OnDisable()
        {
            _item.UseTriggered -= OnUseTriggered;
            StopLoop(ref _heldInstance);
            StopLoop(ref _stateInstance);
        }

        public override void OnStartServer()
        {
            _nextImpactTime = Time.time + SpawnQuietTime;
            _item.ServerPickedUp += OnServerPickedUp;
            _item.ServerDropped += OnServerDropped;
            _item.ServerThrown += OnServerThrown;
            _item.ServerHandEntered += OnServerHandEntered;
            _item.ServerHandExited += OnServerHandExited;
        }

        public override void OnStopServer()
        {
            _item.ServerPickedUp -= OnServerPickedUp;
            _item.ServerDropped -= OnServerDropped;
            _item.ServerThrown -= OnServerThrown;
            _item.ServerHandEntered -= OnServerHandEntered;
            _item.ServerHandExited -= OnServerHandExited;
        }

        public override void OnStartClient() => RefreshLoops();

        // ---- Server triggers ----

        private void OnServerPickedUp(PlayerInventory _) => ServerPlay(Slot.Pickup, 0f);

        private void OnServerThrown()
        {
            _throwFrame = Time.frameCount; // the drop caused by this throw must stay silent
            ServerPlay(Slot.Throw, 0f);
        }

        private void OnServerDropped(PlayerInventory _)
        {
            SetHeldLoop(false);
            if (_throwFrame != Time.frameCount) ServerPlay(Slot.Drop, 0f);
        }

        private void OnServerHandEntered(PlayerInventory _) => SetHeldLoop(true);

        private void OnServerHandExited(PlayerInventory _) => SetHeldLoop(false);

        private void SetHeldLoop(bool on)
        {
            _heldLoopOn = on;
            if (isClient) RefreshLoops();
        }

        private void OnCollisionEnter(Collision collision)
        {
            // Server-only detection, same reasoning as SFXPhysicsObject (clients only see interpolated transforms).
            if (!isServer || !enabled || impact.sound.IsEmpty || Time.time < _nextImpactTime || _item.GetIsBeingHeld()) return;

            float speed = collision.relativeVelocity.magnitude;
            if (speed < minVelocity) return;

            _nextImpactTime = Time.time + impactCooldown;
            ServerPlay(Slot.Impact, Mathf.InverseLerp(minVelocity, Mathf.Max(maxVelocity, minVelocity + 0.01f), speed));
        }

        [Server]
        private void ServerPlay(Slot slot, float intensity)
        {
            if (GetSlot(slot).sound.IsEmpty) return;
            RpcPlay((byte)slot, intensity);
        }

        [ClientRpc(channel = Channels.Unreliable)]
        private void RpcPlay(byte slotId, float intensity)
        {
            var slot = (Slot)slotId; // byte on the wire: Mirror writes it without needing a writer for a private enum
            // Never throw inside an Rpc (Mirror would disconnect the client): everything below is null/empty safe.
            PlayOneShot(GetSlot(slot), slot == Slot.Impact ? intensity : -1f);
        }

        // ---- Use (client-local on every client, no extra network traffic: Item already tells the other clients) ----

        private void OnUseTriggered(bool pressed) => PlayOneShot(pressed ? usePress : useRelease, -1f);

        // ---- Playing ----

        private ItemSoundSlot GetSlot(Slot slot)
        {
            switch (slot)
            {
                case Slot.Pickup: return pickup;
                case Slot.Drop: return drop;
                case Slot.Throw: return throwSound;
                default: return impact;
            }
        }

        /// <summary>intensity &lt; 0 = no intensity parameter.</summary>
        private void PlayOneShot(ItemSoundSlot slot, float intensity)
        {
            if (!TryResolve(slot, out EventReference eventRef)) return;

            SFXParams[] fixedParams = slot.parameters;
            bool addIntensity = intensity >= 0f && !string.IsNullOrEmpty(intensityParameter);
            int count = (fixedParams?.Length ?? 0) + (addIntensity ? 1 : 0);
            var all = new SFXParams[count];
            int i = 0;
            if (fixedParams != null) foreach (SFXParams p in fixedParams) all[i++] = p;
            if (addIntensity) all[i] = new SFXParams(intensityParameter, intensity);

            SFXManager.SFXOneShot3DAttachedWithParameters(eventRef, all, gameObject);
        }

        private bool TryResolve(ItemSoundSlot slot, out EventReference eventRef)
        {
            eventRef = default;
            if (slot == null || slot.sound.IsEmpty) return false;
            if (slot.sound.TryResolve(out eventRef)) return true;

            // One warning per missing name, never per play.
            if (_warned.Add(slot.sound.name))
            {
                Debug.LogWarning($"ItemSounds '{name}': sound '{slot.sound.name}' not found in the SoundLibrary (put one in Resources/SoundLibrary or on NetworkAudio).", this);
            }

            return false;
        }

        // ---- Loops ----

        private void OnLoopFlagChanged(bool oldValue, bool newValue) => RefreshLoops();

        private void RefreshLoops()
        {
            if (!isActiveAndEnabled) return;
            ApplyLoop(ref _heldInstance, heldLoop, _heldLoopOn);
            ApplyLoop(ref _stateInstance, stateLoop, _stateLoopOn);
        }

        private void ApplyLoop(ref EventInstance instance, ItemSoundSlot slot, bool shouldPlay)
        {
            if (!shouldPlay)
            {
                StopLoop(ref instance);
                return;
            }

            if (instance.isValid() || !TryResolve(slot, out EventReference eventRef)) return;

            instance = RuntimeManager.CreateInstance(eventRef);
            if (slot.parameters != null)
            {
                foreach (SFXParams p in slot.parameters) instance.setParameterByName(p.name, p.value, false);
            }

            instance.set3DAttributes(transform.position.To3DAttributes());
            RuntimeManager.AttachInstanceToGameObject(instance, gameObject, false);
            instance.start();
        }

        private static void StopLoop(ref EventInstance instance)
        {
            if (!instance.isValid()) return;

            instance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            instance.release();
            instance = default;
        }
    }
}
