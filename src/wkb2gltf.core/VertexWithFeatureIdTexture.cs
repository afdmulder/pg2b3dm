using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Geometry.VertexTypes;
using SharpGLTF.Memory;
using SharpGLTF.Schema2;

namespace SharpGLTF.Geometry;

[System.Diagnostics.DebuggerDisplay("FeatureId:{BatchId} Surface:{SurfaceId} UV:{TexCoord}")]
public struct VertexWithFeatureIdTexture : IVertexCustom
{
    public const string FEATUREID_ATTR = "_FEATURE_ID_0";
    public const string SURFACEID_ATTR = "_SURFACEID";

    public float BatchId;
    public float SurfaceId;

    public Vector2 TexCoord;

    public VertexWithFeatureIdTexture(
        float batchId,
        float surfaceId,
        Vector2 texCoord)
    {
        BatchId = batchId;
        SurfaceId = surfaceId;
        TexCoord = texCoord;
    }

    IEnumerable<KeyValuePair<string, AttributeFormat>>
        IVertexReflection.GetEncodingAttributes()
    {
        yield return new KeyValuePair<string, AttributeFormat>(
            FEATUREID_ATTR,
            new AttributeFormat(DimensionType.SCALAR));

        yield return new KeyValuePair<string, AttributeFormat>(
            SURFACEID_ATTR,
            new AttributeFormat(DimensionType.SCALAR));

        yield return new KeyValuePair<string, AttributeFormat>(
            "TEXCOORD_0",
            new AttributeFormat(DimensionType.VEC2));
    }

    public int MaxColors => 0;

    public int MaxTextCoords => 1;

    public IEnumerable<string> CustomAttributes
    {
        get
        {
            yield return FEATUREID_ATTR;
            yield return SURFACEID_ATTR;
        }
    }

    public void SetColor(int setIndex, Vector4 color) { }

    public void SetTexCoord(int setIndex, Vector2 coord)
    {
        if (setIndex == 0)
        {
            TexCoord = coord;
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(setIndex));
    }

    public Vector4 GetColor(int index)
    {
        throw new ArgumentOutOfRangeException(nameof(index));
    }

    public Vector2 GetTexCoord(int index)
    {
        if (index == 0)
            return TexCoord;

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    public void Validate() { }

    public object GetCustomAttribute(string attributeName)
    {
        if (attributeName == FEATUREID_ATTR)
            return BatchId;

        if (attributeName == SURFACEID_ATTR)
            return SurfaceId;

        return null;
    }

    public bool TryGetCustomAttribute(
        string attributeName,
        out object value)
    {
        if (attributeName == FEATUREID_ATTR)
        {
            value = BatchId;
            return true;
        }

        if (attributeName == SURFACEID_ATTR)
        {
            value = SurfaceId;
            return true;
        }

        value = null;
        return false;
    }

    public void SetCustomAttribute(
        string attributeName,
        object value)
    {
        if (attributeName == FEATUREID_ATTR)
        {
            BatchId = Convert.ToSingle(value);
            return;
        }

        if (attributeName == SURFACEID_ATTR)
        {
            SurfaceId = Convert.ToSingle(value);
            return;
        }

        throw new ArgumentException($"Unknown attribute: {attributeName}");
    }

    public VertexMaterialDelta Subtract(IVertexMaterial baseValue)
    {
        return default;
    }

    public void Add(in VertexMaterialDelta delta)
    {
    }
}