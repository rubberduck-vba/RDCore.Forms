namespace RDCore.Forms.Model;

/// <summary>
/// The items of a ListBox or ComboBox, in their order, as a program reaches them: its <c>Items</c>.
/// </summary>
/// <remarks>
/// Items are added and removed by the list's own <c>AddItem</c>, <c>RemoveItem</c> and <c>Clear</c> (<see cref="Methods"/>).
/// </remarks>
public sealed class ListItems : ItemCollection<ListItem>
{
    private ListItems(ComponentInstance component)
        : base(component, Properties.Items, item => item.Name.Length > 0 ? item.Name : null, FormError.InvalidPropertyArrayIndex)
    {
    }

    /// <summary>
    /// The items of a ListBox or ComboBox.
    /// </summary>
    /// <param name="component">The ListBox or ComboBox.</param>
    /// <returns>Its items.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="component"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="component"/> is neither a ListBox nor a ComboBox.</exception>
    public static ListItems Of(ComponentInstance component)
    {
        ArgumentNullException.ThrowIfNull(component);
        if (!component.Class.Has(Properties.Items))
            throw new ArgumentException($"{component.Name} is neither a ListBox nor a ComboBox.", nameof(component));
        return new ListItems(component);
    }

    /// <summary>
    /// The index of an item, as it is or as it was before it was changed or moved: the one that has its <see cref="ListItem.Identity"/>.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>Its index, or -1 when the list does not have it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="item"/> is <see langword="null"/>.</exception>
    public int IndexOf(ListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return IndexWhere(other => ReferenceEquals(other.Identity, item.Identity));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// An item whose <see cref="ListItem.Icon"/> has no bytes is put there with none. A <see cref="ListItem.Value"/> that is an object,
    /// <c>Nothing</c> included, or an array is error 13, Type mismatch, and an icon that <see cref="FormPictures.Inspect"/> refuses is 481,
    /// Invalid picture, unless the item there has it.
    /// </remarks>
    public override void Replace(int index, ListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        _ = this[index];
        if (item.Value.Kind is FormValueKind.Object or FormValueKind.Array)
            throw new FormErrorException(FormError.TypeMismatch);
        base.Replace(index, item);
    }

    private protected override ListItem Checked(ListItem item, ListItem current) =>
        IsNoIcon(item.Icon, current.Icon) ? item with { Icon = null } : item;
}
