using Soenneker.Utils.File.Abstract;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AwesomeAssertions;
using Soenneker.Hashing.Blake3.Files.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Hashing.Blake3.Files.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public sealed class Blake3FileUtilTests(Host host) : HostedUnitTest(host)
{
    [Test]
    public async Task File_and_recursive_directory_hashes_match_core_digests(CancellationToken cancellationToken)
    {
        var util = Resolve<IBlake3FileUtil>(true);
        DirectoryInfo root = Directory.CreateTempSubdirectory();
        try
        {
            string first = Path.Combine(root.FullName, "first.txt");
            string second = Path.Combine(root.CreateSubdirectory("nested").FullName, "second.txt");
            await Resolve<IFileUtil>(true).Write(first, "abc", cancellationToken: cancellationToken);
            await Resolve<IFileUtil>(true).Write(second, "xyz", cancellationToken: cancellationToken);

            string digest = await util.HashFile(first, cancellationToken);
            digest.Should().Be(System.Convert.ToHexStringLower(Blake3Hasher.Hash("abc")));

            var hashes = await util.HashDirectory(root.FullName, cancellationToken);
            hashes.Should().HaveCount(2);
            hashes[first].Should().Equal(Blake3Hasher.Hash("abc"));
            hashes[second].Should().Equal(Blake3Hasher.Hash("xyz"));

            string before = await util.HashDirectoryToAggregateString(root.FullName, cancellationToken);
            await Resolve<IFileUtil>(true).Write(second, "changed", cancellationToken: cancellationToken);
            string after = await util.HashDirectoryToAggregateString(root.FullName, cancellationToken);
            after.Should().NotBe(before);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
