using UnityEngine;

public interface IBrushAction
{
    string GestureClass { get; }
    void Execute(Vector3 worldPosition);
}
