using System;
using System.Collections.Generic;
using System.Numerics;

using SharpGLTF.Geometry.VertexTypes;
using SharpGLTF.Memory;
using SharpGLTF.Schema2;

namespace SharpGLTF.Geometry;

[System.Diagnostics.DebuggerDisplay("Feature:{FeatureId} Surface:{SurfaceId}")]
public struct VertexWithFeatureId : IVertexCustom
{
    public const string FEATUREID_ATTR = "_FEATURE_ID_0";
    public const string SURFACEID_ATTR = "_SURFACEID";

    public float FeatureId;
    public float SurfaceId;

    public VertexWithFeatureId(float featureId, float surfaceId)
    {
        FeatureId = featureId;
        SurfaceId = surfaceId;

        //Console.WriteLine(
        //    $"Feature={FeatureId}  Surface={SurfaceId}");
    }

    public static implicit operator VertexWithFeatureId(float featureId)
    {
        return new VertexWithFeatureId(featureId, 0);
    }

    IEnumerable<KeyValuePair<string, AttributeFormat>>
        IVertexReflection.GetEncodingAttributes()
    {
        yield return new KeyValuePair<string, AttributeFormat>(
            FEATUREID_ATTR,
            new AttributeFormat(DimensionType.SCALAR)
        );

        yield return new KeyValuePair<string, AttributeFormat>(
            SURFACEID_ATTR,
            new AttributeFormat(DimensionType.SCALAR)
        );
    }

    public int MaxColors => 0;
    public int MaxTextCoords => 0;

    public IEnumerable<string> CustomAttributes =>
        throw new NotImplementedException();

    public void SetColor(int setIndex, Vector4 color) { }

    public void SetTexCoord(int setIndex, Vector2 coord) { }

    public Vector4 GetColor(int index)
    {
        throw new ArgumentOutOfRangeException(nameof(index));
    }

    public Vector2 GetTexCoord(int index)
    {
        throw new ArgumentOutOfRangeException(nameof(index));
    }

    public void Validate() { }

    public object GetCustomAttribute(string attributeName)
    {
        if (attributeName == FEATUREID_ATTR)
            return FeatureId;

        if (attributeName == SURFACEID_ATTR)
            return SurfaceId;

        return null;
    }

    public bool TryGetCustomAttribute(string attributeName, out object value)
    {
        if (attributeName == FEATUREID_ATTR) {
            value = FeatureId;
            return true;
        }

        if (attributeName == SURFACEID_ATTR) {
            value = SurfaceId;
            return true;
        }

        value = null;
        return false;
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