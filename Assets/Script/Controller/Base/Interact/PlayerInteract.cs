using System;
using System.Collections.Generic;
using JetBrains.Annotations;
using Mirror;
using UnityEngine;
using FriendSloppy.Core;
using FriendSloppy.Input;

public class PlayerInteract : NetworkBehaviour
{
    public float raycastDistance = 3f;
    public float raycastRadius = 0.1f;
    public float raycastBlockThreshold = 0.5f;
    public LayerMask raycastLayer = -1;
    public IInteractable TargetInteractable;

    private readonly RaycastHit[] _hits = new RaycastHit[16];
    private float _holdInteractTimer;
    private bool _hasHold;
    private PlayerInventory _pi;
    private PlayerController _pc;
    private Camera _cam;
    private bool _isLocked;
    private InteractionUIPanel _interactionUIPanel;
    private ItemPriceDisplayManager _priceDisplayManager;
    private ItemDescriptionDisplayManager _descriptionDisplayManager;
    private Item _currentlyHoveredItem;
    private PlayerHandButtonAnimation _playerHandButtonAnimation;

    public event Action<IInteractable> OnTargetInteractableChanged;

    private bool IsLocked
    {
        get
        {
            bool locked = _pi.holdingItem || (_pc.State == PlayerController.PlayerState.Ragdoll && _pc.hasBody);
            if (_isLocked == locked) return _isLocked;

            _isLocked = locked;
            if (!_isLocked) return _isLocked;

            SetTargetInteractable(null);
            if (MonoSingleton<CursorManager>.Instance != null)
            {
                MonoSingleton<CursorManager>.Instance.SetCursorType(CursorManager.CursorType.Default);
            }

            return _isLocked;
        }
    }

    private void Awake()
    {
        _cam = MonoSingleton<LocalManager>.Instance.mainCamera;
        _pc = GetComponent<PlayerController>();
        _pi = GetComponent<PlayerInventory>();
        _playerHandButtonAnimation = GetComponent<PlayerHandButtonAnimation>();
        _priceDisplayManager = FindFirstObjectByType<ItemPriceDisplayManager>();
        _descriptionDisplayManager = FindFirstObjectByType<ItemDescriptionDisplayManager>();
    }

    private void OnEnable()
    {
        InputEvents.OnInteractEvent += OnInteractEvent;
        OnTargetInteractableChanged += OnTargetInteractableChangedHandler;
    }

    private void OnDisable()
    {
        InputEvents.OnInteractEvent -= OnInteractEvent;
        OnTargetInteractableChanged -= OnTargetInteractableChangedHandler;
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        if (!isLocalPlayer)
        {
            enabled = false;
            return;
        }

        if (MonoSingleton<LocalManager>.Instance != null)
        {
            _interactionUIPanel = MonoSingleton<LocalManager>.Instance.interactionUIPanel;
        }

        MonoSingleton<CursorManager>.Instance.SetCursorType(CursorManager.CursorType.Default);
    }

    private void Update()
    {
        if (IsLocked) return;

        RaycastInteractable();
        HoldInteract();
        UpdateInteractionUI();
    }

    private void RaycastInteractable()
    {
        int hitCount = Physics.SphereCastNonAlloc(
            new Ray(_cam.transform.position, _cam.transform.forward),
            raycastRadius,
            _hits,
            raycastDistance,
            raycastLayer
        );

        Array.Sort(_hits, 0, hitCount, Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance)));

        IInteractable bestInteractable = null;
        float bestAngle = float.MaxValue;
        float blockDistance = raycastDistance + 1f;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.transform == transform) continue;
            if (hit.distance > blockDistance + raycastBlockThreshold) break;

            if (hit.transform.TryGetComponent(out IInteractable interactable))
            {
                Vector3 toTarget = hit.transform.position - _cam.transform.position;
                float angle = Vector3.Angle(_cam.transform.forward, toTarget);
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    bestInteractable = interactable;
                }
            }

            if (!hit.collider.isTrigger && blockDistance >= raycastDistance)
            {
                blockDistance = hit.distance;
            }
        }

        SetTargetInteractable(bestInteractable);
    }

    private void SetTargetInteractable([CanBeNull] IInteractable interactable)
    {
        if (TargetInteractable == interactable) return;

        if (_currentlyHoveredItem != null)
        {
            _priceDisplayManager?.HidePriceForItem(_currentlyHoveredItem);
            _descriptionDisplayManager?.HideDescriptionForItem(_currentlyHoveredItem);
            _currentlyHoveredItem = null;
        }

        if (TargetInteractable != null)
        {
            TargetInteractable.OnHoverExit(this);
            TargetInteractable.OnInteractableChanged -= OnTargetInteractableDataChangedHandler;
        }

        TargetInteractable = interactable;

        if (TargetInteractable != null)
        {
            TargetInteractable.OnInteractableChanged += OnTargetInteractableDataChangedHandler;
            TargetInteractable.OnHover(this);
        }

        if (interactable is Item item && (item.spawnableSo != null))// || item.GetComponent<GachaSphere>() != null))
        {
            _currentlyHoveredItem = item;
            _priceDisplayManager?.ShowPriceForItem(item);
            if (item.ShouldShowHoverDescription)
            {
                _descriptionDisplayManager?.ShowDescriptionForItem(item);
            }
        }

        ResetInteract();
        OnTargetInteractableChanged?.Invoke(TargetInteractable);
    }

    private void OnTargetInteractableDataChangedHandler(IInteractable interactable)
    {
        TargetInteractable?.OnHoverExit(this);
        TargetInteractable?.OnHover(this);
        OnTargetInteractableChanged?.Invoke(interactable);
    }

    private void HoldInteract()
    {
        if (!InputEvents.IsInteractPressed) return;
        if (TargetInteractable == null) return;
        if (!TargetInteractable.IsInteractable || !TargetInteractable.MeetRequirements || !TargetInteractable.HoldInteract) return;
        if (_hasHold) return;

        if (_holdInteractTimer < TargetInteractable.HoldDuration)
        {
            _holdInteractTimer += Time.deltaTime;
            TargetInteractable?.OnHold(this);
            if (TargetInteractable != null)
            {
                TargetInteractable.HoldProgress = Mathf.Clamp01(_holdInteractTimer / TargetInteractable.HoldDuration);
            }

            return;
        }

        _hasHold = true;
        _holdInteractTimer = 0f;
        TargetInteractable?.OnHoldExit(this);
        TargetInteractable?.OnInteract(this);
    }

    private void UpdateInteractionUI()
    {
        if (_interactionUIPanel == null || TargetInteractable == null) return;

        if (TargetInteractable.IsBeingHold && TargetInteractable.HoldInteract)
        {
            _interactionUIPanel.UpdateProgressBar(TargetInteractable.HoldProgress);
            return;
        }

        _interactionUIPanel.UpdateProgressBar(0f);
    }

    private void OnTargetInteractableChangedHandler(IInteractable interactable)
    {
        UpdateInteractionUI(interactable);
        UpdateCursor(interactable);
    }

    private void UpdateInteractionUI(IInteractable interactable)
    {
        if (_interactionUIPanel == null) return;

        if (interactable != null && interactable.IsInteractable && interactable.MeetRequirements)
        {
            _interactionUIPanel.SetItemNameText(interactable.InteractableName);
            _interactionUIPanel.SetTooltip(interactable.TooltipMessage);
            _interactionUIPanel.UpdateProgressBar(0f);
            return;
        }

        _interactionUIPanel.ResetUI();
    }

    private void UpdateCursor(IInteractable interactable)
    {
        if (MonoSingleton<CursorManager>.Instance == null) return;

        if (interactable == null || !interactable.IsInteractable || !interactable.MeetRequirements)
        {
            MonoSingleton<CursorManager>.Instance.SetCursorType(CursorManager.CursorType.Default);
            return;
        }

        MonoSingleton<CursorManager>.Instance.SetCursorType(interactable.CursorType);
    }

    private void OnInteractEvent(bool performed)
    {
        if (!performed)
        {
            ResetInteract();
            return;
        }

        if (TargetInteractable == null) return;
        if (!TargetInteractable.IsInteractable || !TargetInteractable.MeetRequirements || TargetInteractable.HoldInteract) return;

        if (_playerHandButtonAnimation != null && !_pi.holdingItem && TargetInteractable is not Item && TargetInteractable is MonoBehaviour targetBehaviour)
        {
            _playerHandButtonAnimation.PressButton(targetBehaviour.transform);
        }

        TargetInteractable?.OnInteract(this);
    }

    private void ResetInteract()
    {
        _holdInteractTimer = 0f;
        _hasHold = false;
        TargetInteractable?.OnHoldExit(this);

        if (_interactionUIPanel != null && TargetInteractable != null)
        {
            _interactionUIPanel.UpdateProgressBar(0f);
        }
    }
}