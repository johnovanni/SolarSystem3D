using System.Windows.Media.Media3D;

namespace SolarSystem3D.App.Rendering;

/// <summary>Builds the shared meshes used for bodies and rings.</summary>
public static class MeshFactory
{
    /// <summary>Unit sphere centred on the origin.</summary>
    public static MeshGeometry3D UnitSphere(int slices, int stacks)
    {
        var mesh = new MeshGeometry3D();
        for (int st = 0; st <= stacks; st++)
        {
            double phi = Math.PI * st / stacks;
            double z = Math.Cos(phi), r = Math.Sin(phi);
            for (int sl = 0; sl <= slices; sl++)
            {
                double theta = 2 * Math.PI * sl / slices;
                var n = new Vector3D(r * Math.Cos(theta), r * Math.Sin(theta), z);
                mesh.Positions.Add(new Point3D(n.X, n.Y, n.Z));
                mesh.Normals.Add(n);
            }
        }
        int row = slices + 1;
        for (int st = 0; st < stacks; st++)
        for (int sl = 0; sl < slices; sl++)
        {
            int a = st * row + sl, b = a + row;
            mesh.TriangleIndices.Add(a); mesh.TriangleIndices.Add(b); mesh.TriangleIndices.Add(a + 1);
            mesh.TriangleIndices.Add(a + 1); mesh.TriangleIndices.Add(b); mesh.TriangleIndices.Add(b + 1);
        }
        mesh.Freeze();
        return mesh;
    }
}
