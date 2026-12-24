# Methods

A program's code calls a method of the root or of a control through the form's window: [`RDFormsFormWindow.Invoke`](../api/RDCore.Forms.Avalonia.Rendering.RDFormsFormWindow.yml) runs it on the UI thread. Each class lists its methods in [`ComponentClass.Methods`](../api/RDCore.Forms.Model.ComponentClass.yml), shared from [`Methods`](../api/RDCore.Forms.Model.Methods.yml).

```csharp
using RDCore.Forms.Model;
using RDCore.Forms.Model;

// Text1.Move 600, 900 in VB6 code, then Text1.SetFocus.
var text = form.Components.First(c => c.Name == "Text1");
window.Invoke(text, Methods.Move, [FormValue.FromSingle(600), FormValue.FromSingle(900)], CodeUnit.VB6);
window.Invoke(text, Methods.SetFocus, []);
```

An argument left out is `null`, and the list ends at the last one given. A `Variant` parameter takes any value, and the method coerces it.

|Class|Methods|
|---|---|
|Form|`Move`, `Refresh`, `SetFocus`, `TextWidth`, `TextHeight`, `ScaleX`, `ScaleY`|
|MDIForm|`Move`, `SetFocus`|
|UserControl, PropertyPage|`Refresh`|
|A control that can take the focus|`Move`, `Refresh`, `SetFocus`, `ZOrder`|
|PictureBox|`Move`, `Refresh`, `SetFocus`, `ZOrder`, `TextWidth`, `TextHeight`, `ScaleX`, `ScaleY`|
|Label, Frame, Image, Shape|`Move`, `Refresh`, `ZOrder`|
|Line|`Refresh`, `ZOrder`|
|Data|`Move`, `Refresh`, `ZOrder`, `UpdateRecord`, `UpdateControls`: see [Data control](data.md#members-a-running-program-uses)|
|ListBox, ComboBox|`Move`, `Refresh`, `SetFocus`, `ZOrder`, and the list members: see [Lists](lists.md#a-programs-calls)|
|Timer, Menu|None|

## Move

`Move Left, [Top], [Width], [Height]` sets `Left`, then `Top`, `Width` and `Height`, as many as it is given (measured with VB6).

|Rule|Behaviour|
|---|---|
|Unit|The call's unit ([Units](index.md#placement)). In VB6's, a control's values are in its container's scale, and a form's are twips whatever its `ScaleMode`. On a form, the values are the whole window's.|
|Rounding|In VB6's unit, each value is a whole number of twips, rounded half to even.|
|Checks|Every value is checked before any is set. A negative width or height is error 5, a value past a Long in twips is error 6, and Null is error 94.|
|Arguments|`Left` is required (449). An argument left out before one given, as in `Move 600, , 4800`, is error 448.|
|Resize|On the root and on a PictureBox, a `Move` that changes the size raises one Resize, where setting `Width` and then `Height` raises two. A `Move` to the size it already has raises none.|

The window system's smallest size for a window is not modelled: a form takes the size asked for.

## SetFocus

|Situation|Behaviour|
|---|---|
|The form is not shown|Error 5, on a control and on the form.|
|The control is hidden or disabled|Error 5, and nothing changes.|
|Otherwise|The control that had the focus raises its Validate, then its Validated where its value changed, in the call, and a handler that cancels refuses the move with error -2147467259, "Unspecified error". A handler that hides or disables the control makes it error 5. [`ActiveControl`](../api/RDCore.Forms.Avalonia.Rendering.RDFormsFormWindow.yml) names the control at once. After the call returns, the control that had the focus raises LostFocus, then this one GotFocus.|
|The control is on a form that is not the active one|That form is activated, and the control takes the focus after its Activate.|
|The control has the focus already|Nothing.|
|The form's own `SetFocus`, on the active form|Nothing.|
|An OptionButton|It is selected, and raises Click after its GotFocus.|

The events of the move are as the [Form events](form-events.md#leaving-a-control) page gives them, measured in Excel. The other rules are measured with VB6. Two are RDForms' own: a control in a hidden or disabled container refuses the focus with error 5, and the form's own `SetFocus` activates a shown form that is not the active one.

## ZOrder

`ZOrder [Position]` moves a control within its plane in its container (measured with VB6). A windowless control stays under every windowed one, and a container takes its controls with it.

|`Position`|Behaviour|
|---|---|
|0, or none|To the front.|
|1|To the back.|
|An Integer, rounded half to even|0.6 and `"1"` are 1; -0.5 and Empty are 0.|
|Another number, such as 2, -1 or 1.5|Error 5.|
|A string that is not a number, or Null|Error 13.|
|Past an Integer, such as 32768|Error 6.|

## Refresh

`Refresh` draws the component and its contents again. On a form or a PictureBox whose `AutoRedraw` is False, it raises Paint inside the call. VB6's `Refresh` was not measured: this rule is RDForms' own.

## TextWidth and TextHeight

`TextWidth(Str)` and `TextHeight(Str)` measure a text in the `Font` that the form or the PictureBox has at the call, by the rules of [Print](drawing.md#print-textwidth-and-textheight). Each gives a Single in the component's scale, twips where its `ScaleMode` was never set. The text is measured with the fonts of the machine the program runs on, so a width can differ a little from VB6's.

```vb
Me.CurrentX = (Me.ScaleWidth - Me.TextWidth(title)) / 2
Me.Print title
```

A control on an RDForms form is placed in pixels. A length in the form's scale is converted for it:

```vb
Label1.Width = Me.ScaleX(Me.TextWidth(title), vbUser, vbPixels)
```

## ScaleX and ScaleY

`ScaleX(Width, [FromScale], [ToScale])` converts a width from one scale to another, and `ScaleY(Height, [FromScale], [ToScale])` a height. Each gives a Single, not rounded to a pixel.

|Scale|Unit|
|---|---|
|0, `vbUser`|The component's own scale, whatever its `ScaleMode`.|
|1 to 7, `vbTwips` to `vbCentimeters`|A `ScaleMode`'s unit. A character, 4, is 120 twips wide and 240 high.|
|8, `vbHimetric`|0.01 mm, the unit of a picture's size.|
|Left out|Himetric for `FromScale`, and the component's own scale for `ToScale`.|
|Another number|Error 5, `vbContainerPosition` and `vbContainerSize` (9 and 10) included: they are for a UserControl.|

- A length has no place in a scale: `ScaleLeft` and `ScaleTop` do not count, and a scale that runs right to left or bottom to top does not change its sign.
- A scale is an Integer, rounded half to even. Text that is not a number is error 13, and Null is error 94.
- A result past a Single is error 6.

The units and what a scale left out means follow VB6's documentation. What 0 means outside a user scale, the sign and the errors are RDForms' own: they were not measured with VB6.

---
[ACCUEIL](../index.fr.md) • [HOME](../index.md) | [BIENVENUE](../introduction.fr.md) • [WELCOME](../introduction.md) | [DÉMARRER](../getting-started.fr.md) • [GET STARTED](../getting-started.md) | [IMPORTER](../import/vb6.fr.md) • [IMPORT](../import/vb6.md) | CONTROLS | [FORMAT](../format/index.md) | 🌐 [rubberduckvba.ca](https://rubberduckvba.ca)
