[![](https://img.shields.io/nuget/v/soenneker.hashing.blake3.files.svg?style=for-the-badge)](https://www.nuget.org/packages/soenneker.hashing.blake3.files/)
[![](https://img.shields.io/github/actions/workflow/status/soenneker/soenneker.hashing.blake3.files/publish-package.yml?style=for-the-badge)](https://github.com/soenneker/soenneker.hashing.blake3.files/actions/workflows/publish-package.yml)
[![](https://img.shields.io/nuget/dt/soenneker.hashing.blake3.files.svg?style=for-the-badge)](https://www.nuget.org/packages/soenneker.hashing.blake3.files/)

# ![](https://user-images.githubusercontent.com/4441470/224455560-91ed3ee7-f510-4041-a8d2-3fc093025112.png) Soenneker.Hashing.Blake3.Files
### Asynchronous BLAKE3 hashing for files and directories

## Installation

```
dotnet add package Soenneker.Hashing.Blake3.Files
```

## Usage

Import `Soenneker.Hashing.Blake3.Files.Registrars` and call `services.AddBlake3FileUtilAsScoped()` or `services.AddBlake3FileUtilAsSingleton()`. Inject `IBlake3FileUtil` from `Soenneker.Hashing.Blake3.Files.Abstract`. It can hash individual files, entire directories, or produce a single aggregate hash for a directory (useful for integrity checks of a folder’s contents).

| Method | Description |
|--------|-------------|
| `HashFile(path)` | Hash a file and return its BLAKE3 digest as a 64-character hex string. |
| `HashFileToByteArray(path)` | Hash a file and return the 32-byte digest. |
| `HashDirectory(path)` | Hash every file in a directory (recursive); returns a dictionary of file path → 32-byte digest. |
| `HashDirectoryToAggregateString(path)` | Hash all files recursively, sort by path, and hash each length-prefixed relative path plus its content digest into one 64-character directory digest. |

All file and directory methods are async and accept an optional `CancellationToken`. Missing directories, unreadable files, and cancellation are surfaced to the caller; files are never silently omitted from an integrity result. An empty directory returns the BLAKE3 digest of empty input.
