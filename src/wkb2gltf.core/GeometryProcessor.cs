using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;
using Triangulate;
using Wkx;

namespace Wkb2Gltf;

public static class GeometryProcessor
{
    private static Geometry GetGeometry(Geometry multiGeometry, int i)
    {
        switch (multiGeometry) {
            case MultiPolygon multiPolygon:
                return multiPolygon.Geometries[i];
            case MultiLineString multiLineString:
                return multiLineString.Geometries[i];
            case PolyhedralSurface polyhedralSurface:
                return polyhedralSurface.Geometries[i];
            default:
                throw new NotSupportedException($"Geometry type {multiGeometry.GeometryType} is not supported");
        }
    }

    private static int Count (Geometry multiGeometry)
    {
       switch (multiGeometry)
        {
            case MultiPolygon multiPolygon:
                return multiPolygon.Geometries.Count;
            case MultiLineString multiLineString:
                return multiLineString.Geometries.Count;
            case PolyhedralSurface polyhedralSurface:
                return polyhedralSurface.Geometries.Count;
            default:
                throw new NotSupportedException($"Geometry type {multiGeometry.GeometryType} is not supported");
        }
    }

    public static List<Triangle> GetTriangles(Geometry geometry, int batchId, double[] translation = null, double[] scale = null, ShaderColors shadercolors = null, float? radius = null, string textureMapping = "", string geometryProperties = "", byte[] textureImageData = null, string textureMimeType = "", List<GeometryTexture> textures = null,  string labels = null)
    {
        var r = radius.HasValue ? radius.Value : (float)1.0f;

        var textureSets = GetTextureSets(textureMapping, textureImageData, textureMimeType, textures);
        if (CanUseTextureMapping(geometry, textureSets)) {
            var texturedTriangles = GetTexturedTriangles(geometry, batchId, translation, scale, geometryProperties, textureSets, labels);
            if (texturedTriangles.Count > 0) {
                return texturedTriangles;
            }
        }
        



        switch (geometry)
        {
            case LineString lineString:
                return BuildTrianglesFromPolygons(
                    GetTrianglesFromLines(lineString, r, translation, scale),
                    batchId,
                    0);

            case MultiLineString multiLineString:
                return BuildTrianglesFromPolygons(
                    GetTrianglesFromLines(multiLineString, r, translation, scale),
                    batchId,
                    0);

            case Polygon:
            case MultiPolygon:
            case PolyhedralSurface:
                return GetTrianglesFromPolygonGeometry(
                    geometry,
                    batchId,
                    translation,
                    scale,
                    shadercolors,
                    labels);

            case Tin tin:

                var surface = new PolyhedralSurface(
                    tin.Geometries.Select(t => new Polygon(t.ExteriorRing.Points)));

                return GetTrianglesFromPolygonGeometry(
                    surface,
                    batchId,
                    translation,
                    scale,
                    shadercolors,
                    labels);

            default:
                throw new NotSupportedException($"Geometry type {geometry.GeometryType} is not supported");
        }
    }

    public static List<Triangle> GetTriangles(
        GeometryRecord geometryRecord,
        double[] translation = null,
        double[] scale = null)
    {

        Console.WriteLine($"Processing GeometryRecord with BatchId={geometryRecord.BatchId}, SourceId={geometryRecord.SourceId}, Shader={geometryRecord.Shader}, Radius={geometryRecord.Radius}, Labels={geometryRecord.Labels}");
        
        Console.WriteLine($"Processing GeometryRecord Labels=[{geometryRecord.Labels}]");
        
        return GetTriangles(
            geometryRecord.Geometry,
            geometryRecord.BatchId,
            translation,
            scale,
            geometryRecord.Shader,
            geometryRecord.Radius,
            textureMapping: "",
            geometryProperties: "",
            textureImageData: null,
            textureMimeType: "",
            textures: null,
            labels: geometryRecord.Labels);
    }

    private static List<GeometryTexture> GetTextureSets(string textureMapping, byte[] textureImageData, string textureMimeType, List<GeometryTexture> textures)
    {
        var textureSets = new List<GeometryTexture>();
        if (textures != null && textures.Count > 0) {
            textureSets.AddRange(textures.Where(texture => texture != null && texture.IsValid()));
        }

        if (textureSets.Count == 0 && !string.IsNullOrWhiteSpace(textureMapping) && textureImageData != null && textureImageData.Length > 0) {
            textureSets.Add(new GeometryTexture() {
                TextureMapping = textureMapping,
                TextureImageData = textureImageData,
                TextureMimeType = textureMimeType
            });
        }

        return textureSets;
    }

    private static bool CanUseTextureMapping(Geometry geometry, List<GeometryTexture> textureSets)
    {
        return (geometry is Polygon || geometry is MultiPolygon || geometry is PolyhedralSurface)
            && textureSets.Any(texture => texture.IsValid());
    }

    private static List<Triangle> GetTexturedTriangles(Geometry geometry, int batchId, double[] translation, double[] scale, string geometryProperties, List<GeometryTexture> textureSets, string labels = null)
    {
        var parsedTextureSets = textureSets
            .Where(texture => texture.IsValid())
            .Select(texture => new ParsedTextureSet {
                Texture = texture,
                TextureMappings = ParseTextureMappings(texture.TextureMapping)
            })
            .Where(texture => texture.TextureMappings.Count > 0)
            .ToList();

        if (parsedTextureSets.Count == 0) {
            return new List<Triangle>();
        }

        var objectIdsByGeometryIndex = ParseGeometryObjectIds(geometryProperties);
        var mappingObjectIds = parsedTextureSets
            .SelectMany(texture => texture.TextureMappings.Keys)
            .Distinct()
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();

    
        var sourcePolygons = GetGeometries(geometry);
        var surfaceLabels = ParseSurfaceLabels(labels);

        Console.WriteLine($"Parsed labels: {string.Join(",", surfaceLabels)}");
        Console.WriteLine($"Polygon count : {sourcePolygons.Count}");

        var relativePolygons = GetRelativePolygons(sourcePolygons, translation, scale);
        var allTriangles = new List<Triangle>();

        for (var i = 0; i < relativePolygons.Count; i++) {
            var relativePolygon = relativePolygons[i];
            var trianglesForPolygon = GetTrianglesForPolygon(
                relativePolygon,
                batchId,
                GetSurfaceId(surfaceLabels, i));

            var objectId = ResolveObjectId(objectIdsByGeometryIndex, mappingObjectIds, i);
            var isTextured = false;

            if (!string.IsNullOrEmpty(objectId)) {
                foreach (var textureSet in parsedTextureSets) {
                    if (!textureSet.TextureMappings.TryGetValue(objectId, out var polygonTextureCoordinates)) {
                        continue;
                    }

                    var lookup = GetTextureCoordinateLookup(relativePolygon, polygonTextureCoordinates);
                    if (lookup.Count == 0) {
                        continue;
                    }

                    ApplyTexture(trianglesForPolygon, lookup, textureSet.Texture);
                    isTextured = true;
                    break;
                }
            }

            if (!isTextured) {
                foreach (var textureSet in parsedTextureSets) {
                    foreach (var polygonTextureCoordinates in textureSet.TextureMappings.Values) {
                        var lookup = GetTextureCoordinateLookup(relativePolygon, polygonTextureCoordinates);
                        if (lookup.Count == 0) {
                            continue;
                        }

                        ApplyTexture(trianglesForPolygon, lookup, textureSet.Texture);
                        isTextured = true;
                        break;
                    }

                    if (isTextured) {
                        break;
                    }
                }
            }

            allTriangles.AddRange(trianglesForPolygon);
        }

        return allTriangles;
    }

    private static void ApplyTexture(List<Triangle> trianglesForPolygon, Dictionary<string, Vector2> lookup, GeometryTexture texture)
    {
        foreach (var triangle in trianglesForPolygon) {
            if (!TryGetTextureCoordinates(triangle, lookup, out var textureCoordinates)) {
                continue;
            }

            triangle.TextureCoordinates = textureCoordinates;
            triangle.TextureImageData = texture.TextureImageData;
            triangle.TextureMimeType = texture.TextureMimeType;
        }
    }

    private static string ResolveObjectId(Dictionary<int, string> objectIdsByGeometryIndex, List<string> mappingObjectIds, int geometryIndex)
    {
        if (objectIdsByGeometryIndex.TryGetValue(geometryIndex, out var objectId)) {
            return objectId;
        }

        if (objectIdsByGeometryIndex.Count == 1) {
            return objectIdsByGeometryIndex.First().Value;
        }

        if (mappingObjectIds.Count == 1) {
            return mappingObjectIds[0];
        }

        if (objectIdsByGeometryIndex.Count == 0 && geometryIndex >= 0 && geometryIndex < mappingObjectIds.Count) {
            return mappingObjectIds[geometryIndex];
        }

        return string.Empty;
    }

    private class ParsedTextureSet
    {
        public GeometryTexture Texture { get; set; }

        public Dictionary<string, List<List<Vector2>>> TextureMappings { get; set; } = [];
    }

    private static List<Triangle> GetTrianglesForPolygon(Polygon polygon, int batchId, int surfaceId = 0)
    {
        if (polygon.ExteriorRing.Points.Count == 4 && polygon.InteriorRings.Count == 0) {
            return [GetTriangle(polygon, batchId, surfaceId)];
        }

        var multipolygon = new MultiPolygon(new List<Polygon> { polygon });
        var triangulated = Triangulator.Triangulate(multipolygon);
        var triangles = ((MultiPolygon)triangulated).Geometries;
        return GetTriangles(batchId, null, triangles, surfaceId);
    }

    private static Dictionary<string, Vector2> GetTextureCoordinateLookup(Polygon polygon, List<List<Vector2>> polygonTextureCoordinates)
    {
        var lookup = new Dictionary<string, Vector2>();
        var rings = new List<LinearRing>() { polygon.ExteriorRing };
        rings.AddRange(polygon.InteriorRings);

        if (rings.Count != polygonTextureCoordinates.Count) {
            return lookup;
        }

        for (var ringIndex = 0; ringIndex < rings.Count; ringIndex++) {
            var ring = rings[ringIndex];
            var coordinates = polygonTextureCoordinates[ringIndex];
            if (ring.Points.Count != coordinates.Count) {
                return new Dictionary<string, Vector2>();
            }

            for (var i = 0; i < ring.Points.Count; i++) {
                var point = ring.Points[i];
                var coordinate = coordinates[i];
                lookup[ToPointKey(point)] = new Vector2(coordinate.X, 1 - coordinate.Y);
            }
        }

        return lookup;
    }

    private static bool TryGetTextureCoordinates(Triangle triangle, Dictionary<string, Vector2> lookup, out (Vector2, Vector2, Vector2) textureCoordinates)
    {
        var p0 = triangle.GetP0();
        var p1 = triangle.GetP1();
        var p2 = triangle.GetP2();

        var hasP0 = lookup.TryGetValue(ToPointKey(p0), out var t0);
        var hasP1 = lookup.TryGetValue(ToPointKey(p1), out var t1);
        var hasP2 = lookup.TryGetValue(ToPointKey(p2), out var t2);

        if (hasP0 && hasP1 && hasP2) {
            textureCoordinates = (t0, t1, t2);
            return true;
        }

        textureCoordinates = default;
        return false;
    }

    private static Dictionary<int, string> ParseGeometryObjectIds(string geometryProperties)
    {
        var result = new Dictionary<int, string>();
        if (string.IsNullOrWhiteSpace(geometryProperties)) {
            return result;
        }

        var geometryPropertiesJson = JObject.Parse(geometryProperties);
        var rootObjectId = geometryPropertiesJson["objectId"]?.Value<string>();
        if (!string.IsNullOrWhiteSpace(rootObjectId)) {
            result[0] = rootObjectId;
        }

        if (geometryPropertiesJson["children"] is JArray children) {
            var childIndex = 0;
            foreach (var child in children.OfType<JObject>()) {
                var objectId = child["objectId"]?.Value<string>();
                if (string.IsNullOrWhiteSpace(objectId)) {
                    childIndex++;
                    continue;
                }

                var geometryIndex = child["geometryIndex"]?.Value<int?>() ?? childIndex;
                result[geometryIndex] = objectId;
                childIndex++;
            }
        }

        return result;
    }

    private static Dictionary<string, List<List<Vector2>>> ParseTextureMappings(string textureMapping)
    {
        var result = new Dictionary<string, List<List<Vector2>>>();
        var mappingJson = JObject.Parse(textureMapping);
        foreach (var property in mappingJson.Properties()) {
            if (property.Value is not JArray ringMappings) {
                continue;
            }

            var rings = new List<List<Vector2>>();
            foreach (var ringMapping in ringMappings) {
                if (ringMapping is not JArray ringCoordinates) {
                    continue;
                }

                var coordinates = new List<Vector2>();
                foreach (var coordinate in ringCoordinates) {
                    if (coordinate is not JArray textureCoordinate || textureCoordinate.Count < 2) {
                        continue;
                    }

                    var s = textureCoordinate[0].Value<float?>();
                    var t = textureCoordinate[1].Value<float?>();
                    if (!s.HasValue || !t.HasValue) {
                        continue;
                    }

                    coordinates.Add(new Vector2(s.Value, t.Value));
                }

                rings.Add(coordinates);
            }

            result[property.Name] = rings;
        }
        return result;
    }

    private static string ToPointKey(Point point)
    {
        var x = Convert.ToDouble(point.X).ToString("R", CultureInfo.InvariantCulture);
        var y = Convert.ToDouble(point.Y).ToString("R", CultureInfo.InvariantCulture);
        var z = Convert.ToDouble(point.Z).ToString("R", CultureInfo.InvariantCulture);
        return $"{x}|{y}|{z}";
    }

    private static List<Triangle> GetTrianglesFromPolygonGeometry(
        Geometry geometry,
        int batchId,
        double[] translation = null,
        double[] scale = null,
        ShaderColors shadercolors = null,
        string labels = null)
    {
        var sourcePolygons = GetGeometries(geometry);

        var surfaceLabels = ParseSurfaceLabels(labels);

        //Console.WriteLine($"surfaceLabels.Length = {surfaceLabels.Length}");

        //if (surfaceLabels.Length > 0)
        //{
        //    //Console.WriteLine("surfaceLabels = " + string.Join(",", surfaceLabels));
        //}

        var result = new List<Triangle>();
        var globalTriangleIndex = 0;

        for (var polygonIndex = 0; polygonIndex < sourcePolygons.Count; polygonIndex++) {
            var polygon = sourcePolygons[polygonIndex];


            var surfaceId = GetSurfaceId(surfaceLabels, polygonIndex);

            //Console.WriteLine($"polygon={polygonIndex} surfaceId={surfaceId}");

            var trianglePolygons = TriangulateSinglePolygon(
                polygon,
                translation,
                scale);

            foreach (var trianglePolygon in trianglePolygons) {
                var triangle = GetTriangle(
                    trianglePolygon,
                    batchId,
                    surfaceId);

                if (triangle != null && shadercolors != null) {
                    ApplyShader(
                        triangle,
                        shadercolors,
                        sourcePolygons.Count,
                        polygonIndex,
                        globalTriangleIndex);
                }

                if (triangle != null) {
                    result.Add(triangle);
                    globalTriangleIndex++;
                }
            }
        }

        return result;
    }

    private static void ApplyShader(
        Triangle triangle,
        ShaderColors shadercolors,
        int sourcePolygonCount,
        int sourcePolygonIndex,
        int globalTriangleIndex)
    {
        if (shadercolors == null) {
            return;
        }

        if (shadercolors.Count() == sourcePolygonCount) {
            triangle.Shader = shadercolors.ToShader(sourcePolygonIndex);
            return;
        }

        if (globalTriangleIndex < shadercolors.Count()) {
            triangle.Shader = shadercolors.ToShader(globalTriangleIndex);
        }
    }

    private static List<Triangle> BuildTrianglesFromPolygons(
        List<Polygon> polygons,
        int batchId,
        int surfaceId)
    {
        var result = new List<Triangle>();

        foreach (var polygon in polygons) {
            var triangle = GetTriangle(
                polygon,
                batchId,
                surfaceId);

            if (triangle != null)
                result.Add(triangle);
        }

        return result;
    }

    private static List<Polygon> TriangulateSinglePolygon(
        Polygon polygon,
        double[] translation = null,
        double[] scale = null)
    {
        var relativePolygon = GetRelativePolygon(
            polygon,
            translation,
            scale);

        if (IsTriangulated(new List<Polygon> { relativePolygon })) {
            return new List<Polygon> { relativePolygon };
        }

        var multiPolygon = new MultiPolygon(
            new List<Polygon> { relativePolygon });

        var triangles = Triangulator.Triangulate(multiPolygon);

        return ((MultiPolygon)triangles).Geometries;
    }

    private static int GetSurfaceId(int[] surfaceLabels, int polygonIndex)
    {
        //Console.WriteLine($"Length={surfaceLabels.Length}, index={polygonIndex}");

        if (polygonIndex >= 0 && polygonIndex < surfaceLabels.Length)
        {
            //Console.WriteLine($"RETURN {surfaceLabels[polygonIndex]}");
            return surfaceLabels[polygonIndex];
        }

        //Console.WriteLine("RETURN 0");
        return 0;
    }

    private static int[] ParseSurfaceLabels(string labels)
    {
        //Console.WriteLine($"RAW = [{labels}]");

        if (string.IsNullOrWhiteSpace(labels))
            return Array.Empty<int>();

        labels = labels.Trim();

        labels = labels.Trim('(', ')');

        //Console.WriteLine($"TRIM = [{labels}]");

        var colon = labels.IndexOf(':');

        if (colon >= 0)
        {
            labels = labels[(colon + 1)..];
        }

        //Console.WriteLine($"DATA = [{labels}]");

        var result = labels
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => int.Parse(s.Trim()))
            .ToArray();

        //Console.WriteLine($"ParseSurfaceLabels -> {result.Length} values");
        //Console.WriteLine(string.Join(",", result));

        return result;
    }

    private static Polygon GetRelativePolygon(
        Polygon polygon,
        double[] translation = null,
        double[] scale = null)
    {
        var exteriorRing = new LinearRing();
        var interiorRings = new List<LinearRing>();

        foreach (var point in polygon.ExteriorRing.Points) {
            exteriorRing.Points.Add(
                ToRelativePoint(
                    point,
                    translation,
                    scale));
        }

        foreach (var interiorRing in polygon.InteriorRings) {
            var relativeInteriorRing = new LinearRing();

            foreach (var point in interiorRing.Points) {
                relativeInteriorRing.Points.Add(
                    ToRelativePoint(
                        point,
                        translation,
                        scale));
            }

            interiorRings.Add(relativeInteriorRing);
        }

        return new Polygon(
            exteriorRing,
            interiorRings);
    }

    private static List<Polygon> GetTrianglesFromLines(MultiLineString line, float radius, double[] translation = null, double[] scale = null, int? tabularSegments = 64, int? radialSegments = 8)
    {
        var relativeLine = GetRelativeLine(line, translation, scale);
        var triangles = Triangulator.Triangulate(relativeLine, radius, radialSegments: radialSegments);
        return triangles.Geometries;
    }

    private static List<Polygon> GetTrianglesFromLines(LineString line, float radius, double[] translation = null, double[] scale = null, int? tabularSegments = 64, int? radialSegments = 8)
    {
        var relativeLine = GetRelativeLine(line, translation, scale);
        var triangles = Triangulator.Triangulate(relativeLine, radius, radialSegments: radialSegments);
        return triangles.Geometries;
    }


    private static List<Polygon> GetTrianglesFromPolygons(Geometry geometry, double[] translation = null, double[] scale = null)
    {
        var geometries = GetGeometries(geometry);

        var isTriangulated = IsTriangulated(geometries);

        var relativePolygons = GetRelativePolygons(geometries, translation, scale);
        var m1 = new MultiPolygon(relativePolygons);

        if (!isTriangulated) {
            var triangles = Triangulator.Triangulate(m1);
            geometries = ((MultiPolygon)triangles).Geometries;
        }
        else {
            geometries = m1.Geometries;
        }

        return geometries;
    }

    private static List<Polygon> GetGeometries(Geometry geometry)
    {
        switch (geometry)
        {
            case Polygon polygon:
                return new List<Polygon>() { polygon };
            case MultiPolygon multiPolygon:
                return multiPolygon.Geometries;
            case PolyhedralSurface surface:
                return surface.Geometries;
            default:
                throw new NotSupportedException($"Geometry type {geometry.GeometryType} is not supported");
        }
    }

    private static MultiLineString GetRelativeLine(MultiLineString multiline, double[] translation = null, double[] scale = null)
    {
        var result = new MultiLineString();
        foreach (var line in multiline.Geometries) {
            var relativeLine = GetRelativeLine(line, translation, scale);
            result.Geometries.Add(relativeLine);
        }
        return result;
    }

    private static LineString GetRelativeLine(LineString line, double[] translation = null, double[] scale = null)
    {
        var result = new LineString();
        foreach (var pnt in line.Points) {
            var relativePoint = ToRelativePoint(pnt, translation, scale);
            result.Points.Add(relativePoint);
        }
        return result;
    }

    private static List<Polygon> GetRelativePolygons(List<Polygon> geometries, double[] translation = null, double[] scale = null)
    {
        var relativePolygons = new List<Polygon>();

        foreach (var geometry in geometries) {
            var exteriorRing = new LinearRing();
            var interiorRings = new List<LinearRing>();
            foreach (var point in geometry.ExteriorRing.Points) {
                var relativePoint = ToRelativePoint(point, translation, scale);
                exteriorRing.Points.Add(relativePoint);
            }

            foreach (var interiorRing in geometry.InteriorRings) {
                var relativeInteriorRing = new LinearRing();
                foreach (var point in interiorRing.Points) {
                    var relativePoint = ToRelativePoint(point, translation, scale);
                    relativeInteriorRing.Points.Add(relativePoint);
                }
                interiorRings.Add(relativeInteriorRing);
            }
            var relativePolygon = new Polygon(exteriorRing, interiorRings);
            relativePolygons.Add(relativePolygon);
        }

        return relativePolygons;
    }

    private static List<Triangle> GetTriangles(int batchId, ShaderColors shadercolors, List<Polygon> geometries, int surfaceId = 0)
    {
        var degenerated_triangles = 0;
        var allTriangles = new List<Triangle>();
        for (var i = 0; i < geometries.Count; i++) {
            var geometry = geometries[i];
            var triangle = GetTriangle(geometry, batchId, surfaceId);

            if (triangle != null && shadercolors != null) {
                shadercolors.Validate(geometries.Count);
                triangle.Shader = shadercolors.ToShader(i);
            }

            if (triangle != null) {
                allTriangles.Add(triangle);
            }
            else {
                degenerated_triangles++;
            }
        }

        return allTriangles;
    }

    public static Triangle GetTriangle(Polygon geometry, int batchId, int surfaceId = 0)
    {
        var pnts = geometry.ExteriorRing.Points;
        if (pnts.Count != 4) {
            throw new ArgumentOutOfRangeException($"Expected number of vertices in triangles: 4, actual: {pnts.Count}");
        }

        var triangle = new Triangle(pnts[0], pnts[1], pnts[2], batchId, surfaceId);

        return triangle;
    }

    private static Point ToRelativePoint(Point pnt, double[] translation = null, double[] scale = null)
    {
        Point res;
        if (translation != null) {
            res = new Point((double)pnt.X - translation[0], (double)pnt.Y - translation[1], pnt.Z - translation[2]);
        }
        else {
            res = pnt;
        }
        if (scale != null) {
            res = new Point((double)res.X * scale[0], (double)res.Y * scale[1], res.Z * scale[2]);
        }

        return res;
    }

    private static bool IsTriangulated(List<Polygon> polygons)
    {
        foreach (var polygon in polygons) {
            if (polygon.ExteriorRing.Points.Count != 4) {
                return false;
            }
        }
        return true;
    }
}
