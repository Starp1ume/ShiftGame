using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>设置页的一行：左右键或点击两边改变数值，回车换到下一个值。</summary>
public class OptionRow : Selectable, IPointerClickHandler, ISubmitHandler
{
    private Text label;
    private string title;
    private Func<string> read;
    private Action<int> change;

    public void Set(Text text, string name, Func<string> value, Action<int> step)
    {
        label = text;
        title = name;
        read = value;
        change = step;
        Show();
    }

    public override void OnMove(AxisEventData move)
    {
        if (move.moveDir == MoveDirection.Left) Step(-1);
        else if (move.moveDir == MoveDirection.Right) Step(1);
        else base.OnMove(move);
    }

    public void OnSubmit(BaseEventData submit) => Step(1);

    public void OnPointerClick(PointerEventData click)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, click.position, click.pressEventCamera, out Vector2 point);
        Step(point.x < 0f ? -1 : 1);
    }

    private void Step(int direction)
    {
        change(direction);
        Show();
    }

    private void Show() => label.text = title + "    <  " + read() + "  >";
}
