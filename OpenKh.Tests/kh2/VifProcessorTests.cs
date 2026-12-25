using OpenKh.Kh2.Models.VIF;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace OpenKh.Tests.kh2
{
    public class VifProcessorTests
    {
        private const int HardLimit = 0xFF;

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void StartNewPacketWhenTheNextFaceWouldExceedTheHardLimit(bool uncompressed)
        {
            // After 26 single-weight faces there is no room left for the worst case
            // of the multi-weight face, which fits in a new packet.
            var mesh = CreateMesh(Enumerable.Repeat(1, 26).Append(4));

            var packets = Divide(mesh, uncompressed);

            Assert.Equal(new[] { 26 * 3, 3 }, packets.Select(x => x.UvCoords.Count));
            Assert.All(packets, x => Assert.True(x.getPacketLengthInVPUWithBones() < HardLimit));
            Assert.Equal(
                mesh.Faces.SelectMany(x => x.Vertices).Select(x => x.UvCoord),
                packets.SelectMany(x => x.UvCoords));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DoNotCreateEmptyPacketWhenTheFirstFaceExceedsTheMemoryLimit(bool uncompressed)
        {
            var mesh = CreateMesh(new[] { 13 });
            var worstCase = mesh.Faces[0].worstCaseScenarioVpuSize();
            Assert.InRange(worstCase, VifProcessor.MEMORY_LIMIT, HardLimit - 5);

            var packet = Assert.Single(Divide(mesh, uncompressed));

            Assert.Equal(3, packet.UvCoords.Count);
        }

        [Theory]
        [InlineData(false, 0)]
        [InlineData(false, 1)]
        [InlineData(true, 0)]
        [InlineData(true, 1)]
        public void ThrowWhenSingleFaceDoesNotFitInPacket(bool uncompressed, int precedingFaces)
        {
            var mesh = CreateMesh(Enumerable.Repeat(1, precedingFaces).Append(16));

            var ex = Assert.Throws<Exception>(() => Divide(mesh, uncompressed));

            Assert.Contains("DmaVifPacket size exceeded", ex.Message);
        }

        private static List<VifPacket> Divide(VifMesh mesh, bool uncompressed) => uncompressed
            ? VifProcessor.divideMeshInPacketsUncompressed(mesh)
            : VifProcessor.divideMeshInPackets(mesh);

        // Creates one face for each entry, whose vertices are bound to that many bones.
        private static VifMesh CreateMesh(IEnumerable<int> weightCountPerFace)
        {
            var mesh = new VifMesh();
            var vertexCount = 0;
            foreach (var weightCount in weightCountPerFace)
            {
                mesh.Faces.Add(new VifCommon.VifFace(
                    CreateVertex(vertexCount++, weightCount),
                    CreateVertex(vertexCount++, weightCount),
                    CreateVertex(vertexCount++, weightCount)));
            }

            return mesh;
        }

        private static VifCommon.VifVertex CreateVertex(int index, int weightCount) => new VifCommon.VifVertex
        {
            UvCoord = new VifCommon.UVCoord((short)index, 0),
            RelativePositions = Enumerable.Range(0, weightCount)
                .Select(bone => new VifCommon.BoneRelativePosition
                {
                    BoneIndex = bone,
                    Coord = new Vector3(index, bone, 0),
                    Weight = 1f / weightCount
                })
                .ToList()
        };
    }
}
