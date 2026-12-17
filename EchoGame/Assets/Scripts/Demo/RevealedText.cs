using UnityEngine;
using UnityEngine.UI;

// Переносы остаются на месте во время печати. Строка создаётся один раз на реплику.
public class RevealedText : Text
{
    int visible = int.MaxValue;
    public int Visible
    {
        set
        {
            visible = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        base.OnPopulateMesh(mesh);
        if (visible >= text.Length) return;
        var vertex = new UIVertex();
        for (int i = visible * 4; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.color = Color.clear;
            mesh.SetUIVertex(vertex, i);
        }
    }
}
