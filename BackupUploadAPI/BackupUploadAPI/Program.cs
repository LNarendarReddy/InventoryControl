using Dropbox.Api;
using Dropbox.Api.Files;
using System;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace BackupUploadAPI
{
    internal static class Program
    {
        internal static string Setting(string key)
        {
            string value = ConfigurationManager.AppSettings[key];
            if (string.IsNullOrWhiteSpace(value)) throw new ConfigurationErrorsException("Missing " + key);
            return value;
        }

        internal static string Remote(string mode, string file)
        {
            string folder = Setting(mode == "ProdLog" ? "ProdTarget" : mode + "Target").Trim('/');
            if (mode == "ProdLog")
            {
                if (!folder.EndsWith("/Warehouse", StringComparison.OrdinalIgnoreCase))
                    throw new ConfigurationErrorsException("ProdTarget must end in /Warehouse for transaction logs.");
                folder += "/Logs";
            }
            return "/" + (folder.Length == 0 ? "" : folder + "/") + file;
        }

        internal static void EnsureLogFolder(DropboxClient client)
        {
            string path = Remote("ProdLog", "").TrimEnd('/');
            try
            {
                if (!client.Files.GetMetadataAsync(path).GetAwaiter().GetResult().IsFolder)
                    throw new IOException("Expected a Dropbox folder at " + path);
            }
            catch (ApiException<GetMetadataError> ex) when
                (ex.ErrorResponse.IsPath && ex.ErrorResponse.AsPath.Value.IsNotFound)
            {
                string parent = path.Substring(0, path.LastIndexOf('/'));
                if (!client.Files.GetMetadataAsync(parent).GetAwaiter().GetResult().IsFolder)
                    throw new IOException("Missing Dropbox warehouse folder: " + parent);
                client.Files.CreateFolderV2Async(path, autorename: false).GetAwaiter().GetResult();
            }
        }

        // Dropbox content hash uses a SHA-256 digest of the ordered 4 MiB block digests.
        internal static string ContentHash(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var block = SHA256.Create())
            using (var all = SHA256.Create())
            {
                var buffer = new byte[4 * 1024 * 1024];
                while (stream.Position < stream.Length)
                {
                    int count = 0, read;
                    while (count < buffer.Length &&
                        (read = stream.Read(buffer, count, buffer.Length - count)) > 0) count += read;
                    byte[] digest = block.ComputeHash(buffer, 0, count);
                    all.TransformBlock(digest, 0, digest.Length, digest, 0);
                }
                all.TransformFinalBlock(new byte[0], 0, 0);
                return BitConverter.ToString(all.Hash).Replace("-", "").ToLowerInvariant();
            }
        }

        internal static FileMetadata Find(DropboxClient client, string path)
        {
            try
            {
                var entry = client.Files.GetMetadataAsync(path).GetAwaiter().GetResult();
                if (!entry.IsFile) throw new IOException("Expected Dropbox file at " + path);
                return entry.AsFile;
            }
            catch (ApiException<GetMetadataError> ex) when
                (ex.ErrorResponse.IsPath && ex.ErrorResponse.AsPath.Value.IsNotFound)
            {
                return null;
            }
        }

        internal static FileMetadata Confirm(FileMetadata file, long size, string hash)
        {
            if (file == null || file.Size != (ulong)size || file.ContentHash != hash ||
                string.IsNullOrEmpty(file.Rev))
                throw new InvalidDataException("Dropbox size, content or revision could not be confirmed.");
            return file;
        }

        internal static FileMetadata Send(DropboxClient client, string path, string destination, string hash)
        {
            var metadata = Find(client, destination);
            if (metadata == null)
            {
                DropboxFastRepository.UploadFile(client, path, destination).GetAwaiter().GetResult();
                metadata = Find(client, destination);
            }
            return Confirm(metadata, new FileInfo(path).Length, hash);
        }

        private static int Main(string[] args)
        {
            try
            {
                if (args.Length == 0) throw new ArgumentException("Supply a backup mode.");
                string mode = args[0];
                if (mode == "ProdLog" || mode == "ProdLogStatus" || mode == "ProdLogCleanup")
                    return LogTransfers.Run(args);

                var source = new DirectoryInfo(Setting(mode + "Source"));
                bool prod = mode == "Prod";
                FileInfo input;
                if (prod && args.Length == 2)
                {
                    if (!Regex.IsMatch(args[1], @"^NSRetail_FULL_[0-9]{8}_[0-9]{6}\.bak\z"))
                        throw new ArgumentException("Invalid full backup filename.");
                    input = new FileInfo(Path.Combine(source.FullName, args[1]));
                }
                else
                    input = source.GetFiles(prod ? "*.bak" : "*").OrderByDescending(f => f.LastWriteTime).First();

                Console.WriteLine("Input File : " + input.FullName);
                using (var client = DropboxFastRepository.OpenClient())
                {
                    var target = Remote(mode, input.Name);
                    if (!prod)
                        DropboxFastRepository.UploadFile(client, input.FullName, target).GetAwaiter().GetResult();
                    else
                    {
                        using (File.OpenRead(input.FullName))
                            Send(client, input.FullName, target, ContentHash(input.FullName));
                        Console.WriteLine("Upload completed: " + target);
                    }
                }
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine("Error while uploading or processing backup: " + error.Message);
                return 1;
            }
        }
    }
}
