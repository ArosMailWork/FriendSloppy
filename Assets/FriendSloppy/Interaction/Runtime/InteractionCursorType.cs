namespace FriendSloppy.Interaction
{
    /// <summary>
    /// Cursor an interactable asks for. Values keep the order of the old <c>CursorManager.CursorType</c>
    /// so serialized interactables stay valid. The UI/App layer maps it to a real cursor.
    /// </summary>
    public enum InteractionCursorType
    {
        Default,
        Interact,
        Forbidden,
        Speak,
        Play,
        Custom,
        PointUI,
        Lock,
        Unlock
    }
}
