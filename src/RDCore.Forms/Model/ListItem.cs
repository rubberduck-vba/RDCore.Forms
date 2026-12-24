namespace RDCore.Forms.Model;

/// <summary>
/// One item of a ListBox or ComboBox: an item of its <see cref="Properties.Items"/>. Two are equal where their texts, names, tags and the
/// values they were given are the same and their icons have the same bytes, whatever their <see cref="Identity"/>.
/// </summary>
/// <param name="Text">What the list shows.</param>
public sealed record ListItem(string Text)
{
    /// <summary>
    /// The text a program finds the item by; none where it is empty. No two items of a list have the same name, compared without regard
    /// to case.
    /// </summary>
    public string Name { get; init; } = "";

    /// <summary>
    /// What a program keeps on the item for its own use.
    /// </summary>
    public string Tag { get; init; } = "";

    private readonly FormValue? own;

    /// <summary>
    /// What the item stands for, such as the number of a record: the value it was given, of the type it was given, or its
    /// <see cref="Text"/> where it was given none. A list's <c>SelectedValue</c> is its selected item's. VB6's <c>ItemData(Index)</c> is
    /// this value as a Long, and 0 for an item that was given none.
    /// </summary>
    public FormValue Value
    {
        get => own ?? FormValue.FromString(Text);
        init => own = value;
    }

    // Whether the item was given a value, so that it does not follow its text.
    internal bool HasOwnValue => own is not null;

    /// <summary>
    /// The picture shown before the item's text, as the bytes of its file, or <see langword="null"/> for none. An RD-VBA addition: VB6's
    /// ListBox and ComboBox show no pictures.
    /// </summary>
    public byte[]? Icon { get; init; }

    /// <summary>
    /// What makes the item itself, compared by reference: a copy made by a <see langword="with"/> expression has the same one, so an item
    /// that is changed, or moved in its list, is still the same item. The items of two components never share one.
    /// </summary>
    public object Identity { get; private init; } = new();

    /// <inheritdoc/>
    public bool Equals(ListItem? other) =>
        other is not null && Text == other.Text && Name == other.Name && Tag == other.Tag && Nullable.Equals(own, other.own)
        && (Icon is null ? other.Icon is null : other.Icon is not null && Icon.AsSpan().SequenceEqual(other.Icon));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Text, Name, Tag, own, Icon?.Length);

    // The items of a legacy file with its ItemData, the Long of each item's place, or 0 past the data's end. Data that is 0 for every item
    // says nothing, and gives none a value; other data gives one to every item that has none, 0 included.
    internal static ListItem[] WithItemData(IReadOnlyList<ListItem> items, IReadOnlyList<int> data)
    {
        int DataOf(int index) => index < data.Count ? data[index] : 0;
        return Enumerable.Range(0, items.Count).All(index => DataOf(index) == 0)
            ? [.. items]
            : [.. items.Select((item, index) => item.HasOwnValue ? item : item with { Value = FormValue.FromLong(DataOf(index)) })];
    }

    // A property's value as a copy of its component takes it: the items of a list or a StatusBar are new ones, with the same values.
    internal static object? ForCopy(object? value) => value switch
    {
        IReadOnlyList<ListItem> items => items.Select(item => item with { Identity = new object() }).ToArray(),
        IReadOnlyList<StatusBarItem> items => items.Select(item => item with { Identity = new object() }).ToArray(),
        _ => value,
    };
}
