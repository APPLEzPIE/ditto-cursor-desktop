using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace DittoDesktop
{
    internal sealed class Updates
    {
        const string Repo = "APPLEzPIE/ditto-cursor-desktop";
        const string Releases = "https://github.com/" + Repo + "/releases/";
        internal const string Page = Releases + "latest";
        internal static readonly Version Current = new Version(typeof(Updates).Assembly.GetName().Version.ToString(3));
        internal readonly Version Version;
        readonly string digest;
        string FileName { get { return "DittoCursor-" + Version + "-Setup.exe"; } }

        public sealed class Asset
        {
            public string name { get; set; }
            public string digest { get; set; }
        }

        public sealed class Release
        {
            public string tag_name { get; set; }
            public Asset[] assets { get; set; }
        }

        private Updates(Version version, Asset[] assets)
        {
            Version = version;
            foreach (var asset in assets)
                if (asset.name == FileName) digest = asset.digest;
        }

        internal static Updates Parse(string json)
        {
            var release = new JavaScriptSerializer().Deserialize<Release>(json);
            Version version;
            string tag = release.tag_name;
            if (String.IsNullOrEmpty(tag) || tag[0] != 'v' || !Version.TryParse(tag.Substring(1), out version)
                || version.Build < 0 || version.Revision >= 0 || tag != "v" + version || release.assets == null)
                throw new FormatException();
            return new Updates(version, release.assets);
        }

        static HttpWebResponse Get(string url, int timeout)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "DittoCursorDesktop/" + Current;
            request.Timeout = request.ReadWriteTimeout = timeout;
            return (HttpWebResponse)request.GetResponse();
        }

        internal static Updates Latest()
        {
            using (var response = Get("https://api.github.com/repos/" + Repo + "/releases/latest", 20000))
            using (var reader = new StreamReader(response.GetResponseStream()))
                return Parse(reader.ReadToEnd());
        }

        internal void Verify(Stream file)
        {
            using (var hash = SHA256.Create())
            {
                string actual = "sha256:" + BitConverter.ToString(hash.ComputeHash(file)).Replace("-", "");
                if (!String.Equals(actual, digest, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException();
            }
        }

        internal static string InstallArguments(int pid, string directory)
        {
            // NSIS requires /D last, with the absolute directory left unquoted.
            return "/S /UPDATE=" + pid + " /D=" + directory;
        }

        internal string Download()
        {
            if (String.IsNullOrEmpty(digest)) throw new InvalidDataException();
            string dir = Path.Combine(Path.GetTempPath(), "DittoCursor-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, FileName);
            // Construct the asset URL from the fixed repository and validated numeric version.
            using (var response = Get(Releases + "download/v" + Version + "/" + FileName, 60000))
            using (var input = response.GetResponseStream())
            using (var file = new FileStream(path + ".part", FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                input.CopyTo(file);
                file.Position = 0;
                Verify(file);
            }
            File.Move(path + ".part", path);
            return path;
        }
    }
}
