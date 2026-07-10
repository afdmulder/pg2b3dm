using System;
using System.Collections.Generic;
using System.Numerics;

using SharpGLTF.Geometry.VertexTypes;
using SharpGLTF.Memory;
using SharpGLTF.Schema2;

namespace SharpGLTF.Geometry;

[System.Diagnostics.DebuggerDisplay("𝐂:{Color} 𝐔𝐕:{TexCoord}")]
public struct VertexWithBatchId : IVertexCustom
{
    public static implicit operator VertexWithBatchId(float batchId)
    {
        return new VertexWithBatchId(batchId, 0);
    }

    public VertexWithBatchId(float batchId, float surfaceId)
    {
        BatchId = batchId;
        SurfaceId = surfaceId;
    }

    public const string CUSTOMATTRIBUTENAME = "_BATCHID";
    public const string SURFACEID_ATTR = "_SURFACEID";

    public float BatchId;
    public float SurfaceId;

    IEnumerable<KeyValuePair<string, AttributeFormat>> IVertexReflection.GetEncodingAttributes()
    {
        yield return new KeyValuePair<string, AttributeFormat>(CUSTOMATTRIBUTENAME, new AttributeFormat(DimensionType.SCALAR));

        yield return new KeyValuePair<string, AttributeFormat>(SURFACEID_ATTR,new AttributeFormat(DimensionType.SCALAR));

    }

    public int MaxColors => 0;

    public int MaxTextCoords => 0;

    public IEnumerable<string> CustomAttributes => throw new NotImplementedException();

    public void SetColor(int setIndex, Vector4 color) { }

    public void SetTexCoord(int setIndex, Vector2 coord) { }

    public Vector4 GetColor(int index) { throw new ArgumentOutOfRangeException(nameof(index)); }

    public Vector2 GetTexCoord(int index) { throw new ArgumentOutOfRangeException(nameof(index)); }

    public void Validate() { }

    public object GetCustomAttribute(string attributeName)
    {
        if (attributeName == CUSTOMATTRIBUTENAME) return BatchId;
        if (attributeName == SURFACEID_ATTR) return SurfaceId;

        return null;
    }

    public bool TryGetCustomAttribute(string attribute, out object value)
    {
        if (attribute != CUSTOMATTRIBUTENAME) { value = null; return false; }

        if (attribute == SURFACEID_ATTR) {value = SurfaceId; return true;}
        value = BatchId; return true;
    }

    public void SetCustomAttribute(string attributeName, object value)
    {
        throw new NotImplementedException();
    }

    public VertexMaterialDelta Subtract(IVertexMaterial baseValue)
    {
        throw new NotImplementedException();
    }

    public void Add(in VertexMaterialDelta delta)
    {
        throw new NotImplementedException();
    }
}
