using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Geometry;
using SharpGLTF.Geometry.VertexTypes;
using SharpGLTF.Materials;

namespace Wkb2Gltf.Extensions;

public static class PrimitiveBuilderExtentionMethods
{
    public static (int, int, int) AddTriangleWithFeatureId(
        this PrimitiveBuilder<MaterialBuilder, VertexPositionNormal, VertexWithFeatureId, VertexEmpty> prim,
        (Vector3, Vector3, Vector3) triangle,
        Vector3 normal,
        int featureId)
    {
        return prim.AddTriangleWithFeatureId(triangle, normal, featureId, 0);
    }

    public static (int, int, int) AddTriangleWithFeatureId(
        this PrimitiveBuilder<MaterialBuilder, VertexPositionNormal, VertexWithFeatureId, VertexEmpty> prim,
        (Vector3, Vector3, Vector3) triangle,
        Vector3 normal,
        int featureId,
        int surfaceId)
    {
        var vertices = GetVerticesWithFeatureId(triangle, normal, featureId, surfaceId);
        return prim.AddTriangle(vertices[0], vertices[1], vertices[2]);
    }

    public static (int, int, int) AddTriangleWithBatchId(
        this PrimitiveBuilder<MaterialBuilder, VertexPositionNormal, VertexWithBatchId, VertexEmpty> prim,
        (Vector3, Vector3, Vector3) triangle,
        Vector3 normal,
        int batchId)
    {
        return prim.AddTriangleWithBatchId(triangle, normal, batchId, 0);
    }

    public static (int, int, int) AddTriangleWithBatchId(
        this PrimitiveBuilder<MaterialBuilder, VertexPositionNormal, VertexWithBatchId, VertexEmpty> prim,
        (Vector3, Vector3, Vector3) triangle,
        Vector3 normal,
        int batchId,
        int surfaceId)
    {
        var vertices = GetVerticesWithBatchId(triangle, normal, batchId, surfaceId);
        return prim.AddTriangle(vertices[0], vertices[1], vertices[2]);
    }

    public static (int, int, int) AddTriangleWithFeatureIdAndTexCoords(
        this PrimitiveBuilder<MaterialBuilder, VertexPositionNormal, VertexWithFeatureIdTexture, VertexEmpty> prim,
        (Vector3, Vector3, Vector3) triangle,
        Vector3 normal,
        int featureId,
        (Vector2, Vector2, Vector2) textureCoordinates)
    {
        return prim.AddTriangleWithFeatureIdAndTexCoords(
            triangle,
            normal,
            featureId,
            0,
            textureCoordinates);
    }

    public static (int, int, int) AddTriangleWithFeatureIdAndTexCoords(
        this PrimitiveBuilder<MaterialBuilder, VertexPositionNormal, VertexWithFeatureIdTexture, VertexEmpty> prim,
        (Vector3, Vector3, Vector3) triangle,
        Vector3 normal,
        int featureId,
        int surfaceId,
        (Vector2, Vector2, Vector2) textureCoordinates)
    {
        var vertices = GetVerticesWithFeatureIdAndTexCoords(
            triangle,
            normal,
            featureId,
            surfaceId,
            textureCoordinates);

        return prim.AddTriangle(vertices[0], vertices[1], vertices[2]);
    }

    public static (int, int, int) AddTriangleWithBatchIdAndTexCoords(
        this PrimitiveBuilder<MaterialBuilder, VertexPositionNormal, VertexWithBatchIdTexture, VertexEmpty> prim,
        (Vector3, Vector3, Vector3) triangle,
        Vector3 normal,
        int batchId,
        (Vector2, Vector2, Vector2) textureCoordinates)
    {
        return prim.AddTriangleWithBatchIdAndTexCoords(
            triangle,
            normal,
            batchId,
            0,
            textureCoordinates);
    }

    public static (int, int, int) AddTriangleWithBatchIdAndTexCoords(
        this PrimitiveBuilder<MaterialBuilder, VertexPositionNormal, VertexWithBatchIdTexture, VertexEmpty> prim,
        (Vector3, Vector3, Vector3) triangle,
        Vector3 normal,
        int batchId,
        int surfaceId,
        (Vector2, Vector2, Vector2) textureCoordinates)
    {
        var vertices = GetVerticesWithBatchIdAndTexCoords(
            triangle,
            normal,
            batchId,
            surfaceId,
            textureCoordinates);

        return prim.AddTriangle(vertices[0], vertices[1], vertices[2]);
    }

    private static List<VertexBuilder<VertexPositionNormal, VertexWithFeatureId, VertexEmpty>>
        GetVerticesWithFeatureId(
            (Vector3, Vector3, Vector3) triangle,
            Vector3 normal,
            int featureId,
            int surfaceId)
    {
        return new()
        {
            GetVertexBuilderWithFeatureId(triangle.Item1, normal, featureId, surfaceId),
            GetVertexBuilderWithFeatureId(triangle.Item2, normal, featureId, surfaceId),
            GetVertexBuilderWithFeatureId(triangle.Item3, normal, featureId, surfaceId)
        };
    }

    private static List<VertexBuilder<VertexPositionNormal, VertexWithBatchId, VertexEmpty>>
        GetVerticesWithBatchId(
            (Vector3, Vector3, Vector3) triangle,
            Vector3 normal,
            int batchId,
            int surfaceId)
    {
        return new()
        {
            GetVertexBuilderWithBatchId(triangle.Item1, normal, batchId, surfaceId),
            GetVertexBuilderWithBatchId(triangle.Item2, normal, batchId, surfaceId),
            GetVertexBuilderWithBatchId(triangle.Item3, normal, batchId, surfaceId)
        };
    }

    private static List<VertexBuilder<VertexPositionNormal, VertexWithFeatureIdTexture, VertexEmpty>>
        GetVerticesWithFeatureIdAndTexCoords(
            (Vector3, Vector3, Vector3) triangle,
            Vector3 normal,
            int featureId,
            int surfaceId,
            (Vector2, Vector2, Vector2) textureCoordinates)
    {
        return new()
        {
            GetVertexBuilderWithFeatureIdAndTexCoords(triangle.Item1, normal, featureId, surfaceId, textureCoordinates.Item1),
            GetVertexBuilderWithFeatureIdAndTexCoords(triangle.Item2, normal, featureId, surfaceId, textureCoordinates.Item2),
            GetVertexBuilderWithFeatureIdAndTexCoords(triangle.Item3, normal, featureId, surfaceId, textureCoordinates.Item3)
        };
    }

    private static List<VertexBuilder<VertexPositionNormal, VertexWithBatchIdTexture, VertexEmpty>>
        GetVerticesWithBatchIdAndTexCoords(
            (Vector3, Vector3, Vector3) triangle,
            Vector3 normal,
            int batchId,
            int surfaceId,
            (Vector2, Vector2, Vector2) textureCoordinates)
    {
        return new()
        {
            GetVertexBuilderWithBatchIdAndTexCoords(triangle.Item1, normal, batchId, surfaceId, textureCoordinates.Item1),
            GetVertexBuilderWithBatchIdAndTexCoords(triangle.Item2, normal, batchId, surfaceId, textureCoordinates.Item2),
            GetVertexBuilderWithBatchIdAndTexCoords(triangle.Item3, normal, batchId, surfaceId, textureCoordinates.Item3)
        };
    }

    private static VertexBuilder<VertexPositionNormal, VertexWithFeatureId, VertexEmpty>
        GetVertexBuilderWithFeatureId(
            Vector3 position,
            Vector3 normal,
            int featureId,
            int surfaceId)
    {
        var vp = new VertexPositionNormal(position, normal);
        var vt = new VertexWithFeatureId(featureId, surfaceId);

        return new VertexBuilder<VertexPositionNormal, VertexWithFeatureId, VertexEmpty>(vp, vt);
    }

    private static VertexBuilder<VertexPositionNormal, VertexWithBatchId, VertexEmpty>
        GetVertexBuilderWithBatchId(
            Vector3 position,
            Vector3 normal,
            int batchId,
            int surfaceId)
    {
        var vp = new VertexPositionNormal(position, normal);
        var vt = new VertexWithBatchId(batchId, surfaceId);

        return new VertexBuilder<VertexPositionNormal, VertexWithBatchId, VertexEmpty>(vp, vt);
    }

    private static VertexBuilder<VertexPositionNormal, VertexWithFeatureIdTexture, VertexEmpty>
        GetVertexBuilderWithFeatureIdAndTexCoords(
            Vector3 position,
            Vector3 normal,
            int featureId,
            int surfaceId,
            Vector2 textureCoordinate)
    {
        var vp = new VertexPositionNormal(position, normal);
        var vt = new VertexWithFeatureIdTexture(featureId, surfaceId, textureCoordinate);

        return new VertexBuilder<VertexPositionNormal, VertexWithFeatureIdTexture, VertexEmpty>(vp, vt);
    }

    private static VertexBuilder<VertexPositionNormal, VertexWithBatchIdTexture, VertexEmpty>
        GetVertexBuilderWithBatchIdAndTexCoords(
            Vector3 position,
            Vector3 normal,
            int batchId,
            int surfaceId,
            Vector2 textureCoordinate)
    {
        var vp = new VertexPositionNormal(position, normal);
        var vt = new VertexWithBatchIdTexture(batchId, surfaceId, textureCoordinate);

        return new VertexBuilder<VertexPositionNormal, VertexWithBatchIdTexture, VertexEmpty>(vp, vt);
    }
}