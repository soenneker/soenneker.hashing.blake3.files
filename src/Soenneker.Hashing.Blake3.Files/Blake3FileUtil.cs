using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Hashing.Blake3.Files.Abstract;
using Soenneker.Utils.Directory.Abstract;
using Soenneker.Utils.File.Abstract;
using Soenneker.Extensions.String;
using Soenneker.Extensions.ValueTask;

namespace Soenneker.Hashing.Blake3.Files;

public sealed class Blake3FileUtil : IBlake3FileUtil
{
    private readonly IFileUtil _fileUtil;
    private readonly IDirectoryUtil _directoryUtil;

    public Blake3FileUtil(IFileUtil fileUtil, IDirectoryUtil directoryUtil)
    {
        _fileUtil = fileUtil;
        _directoryUtil = directoryUtil;
    }

    public async ValueTask<string> HashFile(string path, CancellationToken cancellationToken = default)
    {
        if (path.IsNullOrWhiteSpace())
            throw new ArgumentNullException(nameof(path));

        byte[] buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        try
        {
            using var hasher = new Blake3Hasher.Incremental();
            // The final digest can reuse the buffer once the last read has completed.
            Memory<byte> digest = buffer.AsMemory(0, 32);
            await HashFile(path, digest, buffer, hasher, cancellationToken).NoSync();
            return Convert.ToHexStringLower(digest.Span);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    public async ValueTask<byte[]> HashFileToByteArray(string path, CancellationToken cancellationToken = default)
    {
        if (path.IsNullOrWhiteSpace())
            throw new ArgumentNullException(nameof(path));

        var result = new byte[32];
        byte[] buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);

        try
        {
            using var hasher = new Blake3Hasher.Incremental();
            await HashFile(path, result, buffer, hasher, cancellationToken).NoSync();
            return result;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    public async ValueTask<Dictionary<string, byte[]>> HashDirectory(string path, CancellationToken cancellationToken = default)
    {
        if (path.IsNullOrWhiteSpace())
            throw new ArgumentNullException(nameof(path));

        bool exists = await _directoryUtil.Exists(path, cancellationToken)
                                          .NoSync();
        if (!exists)
            throw new DirectoryNotFoundException($"The directory does not exist: {path}.");

        List<string> files = await _directoryUtil.GetFilesByExtension(path, "", true, cancellationToken)
                                                 .NoSync();

        var result = new Dictionary<string, byte[]>(files.Count, StringComparer.OrdinalIgnoreCase);
        if (files.Count == 0)
            return result;

        using var hasher = new Blake3Hasher.Incremental();
        byte[] buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        try
        {
            foreach (string filePath in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var hash = new byte[32];
                await HashFile(filePath, hash, buffer, hasher, cancellationToken).NoSync();
                result[filePath] = hash;
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        return result;
    }

    public async ValueTask<string> HashDirectoryToAggregateString(string path, CancellationToken cancellationToken = default)
    {
        if (path.IsNullOrWhiteSpace())
            throw new ArgumentNullException(nameof(path));

        bool exists = await _directoryUtil.Exists(path, cancellationToken)
                                          .NoSync();
        if (!exists)
            throw new DirectoryNotFoundException($"The directory does not exist: {path}.");

        List<string> files = await _directoryUtil.GetFilesByExtension(path, "", true, cancellationToken)
                                                 .NoSync();

        files.Sort(StringComparer.Ordinal);

        using var fileHasher = new Blake3Hasher.Incremental();
        using var aggregateHasher = new Blake3Hasher.Incremental();
        byte[] readBuffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        Memory<byte> fileHash = readBuffer.AsMemory(0, 32);

        try
        {
            foreach (string filePath in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await HashFile(filePath, fileHash, readBuffer, fileHasher, cancellationToken).NoSync();
                AppendLengthPrefixedUtf8(aggregateHasher, Path.GetRelativePath(path, filePath));
                aggregateHasher.Append(fileHash.Span);
            }

            aggregateHasher.FinalizeHash(fileHash.Span);
            return Convert.ToHexStringLower(fileHash.Span);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(readBuffer);
        }
    }

    private async ValueTask HashFile(string path, Memory<byte> destination, byte[] buffer, Blake3Hasher.Incremental hasher, CancellationToken cancellationToken)
    {
        await using FileStream stream = _fileUtil.OpenRead(path, log: false);
        hasher.Reset();

        while (true)
        {
            int read = await stream.ReadAsync(buffer, cancellationToken).NoSync();
            if (read == 0)
                break;

            hasher.Append(buffer.AsSpan(0, read));
        }

        hasher.FinalizeHash(destination.Span);
    }

    private static void AppendLengthPrefixedUtf8(Blake3Hasher.Incremental hasher, string value)
    {
        // A UTF-16 code unit takes at most three UTF-8 bytes. Encode short paths once.
        int capacity = value.Length <= 512 / 3 ? value.Length * 3 : Encoding.UTF8.GetByteCount(value);
        byte[]? rented = null;
        Span<byte> bytes = capacity <= 512
            ? stackalloc byte[capacity]
            : (rented = ArrayPool<byte>.Shared.Rent(capacity)).AsSpan(0, capacity);

        try
        {
            int written = Encoding.UTF8.GetBytes(value, bytes);
            Span<byte> length = stackalloc byte[sizeof(int)];
            BinaryPrimitives.WriteInt32LittleEndian(length, written);
            hasher.Append(length);
            hasher.Append(bytes[..written]);
        }
        finally
        {
            if (rented is not null)
                ArrayPool<byte>.Shared.Return(rented);
        }
    }
}
