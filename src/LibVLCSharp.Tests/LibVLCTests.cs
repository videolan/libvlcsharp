using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using LibVLCSharp;
using NUnit.Framework;

namespace LibVLCSharp.Tests
{
    [TestFixture]
    public class LibVLCTests : BaseSetup
    {
        [Test]
        public void DisposeInstanceNativeRelease()
        {
            _libVLC.Dispose();
            Assert.AreEqual(IntPtr.Zero, _libVLC.NativeReference);
        }

        [Test]
        public void CreateWithNullOptions([Values] bool enableDebugLogs)
        {
            using var libVLC = new LibVLC(enableDebugLogs, null);
            Assert.AreNotEqual(IntPtr.Zero, libVLC.NativeReference);
        }

        [Test]
        public void LogObjectBindingIsAvailable()
        {
            NativeBindingAssertions.HasDllImport(typeof(LibVLC), "LibVLCLogGetObject", "libvlc_log_get_object");
        }

        [Test]
        public void HttpAuthTokenBindingIsAvailable()
        {
            var method = NativeBindingAssertions.NativeMethod(typeof(LibVLC), "LibVLCAddHttpAuthToken");
            NativeBindingAssertions.HasDllImport(method, "libvlc_add_http_auth_token");
            NativeBindingAssertions.HasParameterTypes(method, typeof(IntPtr), typeof(IntPtr), typeof(IntPtr),
                typeof(IntPtr[]), typeof(UIntPtr), typeof(IntPtr));
        }

        [Test]
        public void AddHttpAuthToken()
        {
            const string origin = "https://api.example.com:8443";

            Assert.True(_libVLC.AddHttpAuthToken(origin, "token"));
            Assert.True(_libVLC.AddHttpAuthToken(origin, "token", "realm", "media.read", "keys.read"));
            Assert.True(_libVLC.AddHttpAuthToken(origin, null, "realm", "media.read"));
            Assert.True(_libVLC.AddHttpAuthToken(origin, null));

            Assert.False(_libVLC.AddHttpAuthToken("http://api.example.com", "token"), "only HTTPS origins are accepted");
        }

        [Test]
        public void AddHttpAuthTokenRejectsNullOriginAndScopes()
        {
            Assert.Throws<ArgumentNullException>(() => _libVLC.AddHttpAuthToken(null, "token"));
            Assert.Throws<ArgumentException>(() => _libVLC.AddHttpAuthToken("https://example.com", "token", null, "read", null));
        }

        [Test]
        public void RemovedLibVLC3AddInterfaceIsNotExposed()
        {
            Assert.Null(typeof(LibVLC).GetMethod("AddInterface", BindingFlags.Instance | BindingFlags.Public));
            Assert.False(NativeBindingAssertions.NativeMethods(typeof(LibVLC))
                .Any(m => NativeBindingAssertions.DllImportEntryPoint(m) == "libvlc_add_intf"));
        }

        [Test]
        public void AudioFilters()
        {
            var audioFilters = _libVLC.AudioFilters;
            foreach (var filter in audioFilters)
            {
                Debug.WriteLine(filter.Help);
                Debug.WriteLine(filter.LongName);
                Debug.WriteLine(filter.Name);
                Debug.WriteLine(filter.ShortName);
            }
        }

        [Test]
        public void VideoFilters()
        {
            var videoFilters = _libVLC.VideoFilters;
            foreach (var filter in videoFilters)
            {
                Debug.WriteLine(filter.LongName);
                Debug.WriteLine(filter.Name);
                Debug.WriteLine(filter.ShortName);
            }
        }

        [Test]
        public void AudioOutputs()
        {
            var audioOuputs = _libVLC.AudioOutputs;
            foreach (var audioOutput in audioOuputs)
            {
                Debug.WriteLine(audioOutput.Name);
                Debug.WriteLine(audioOutput.Description);
            }
        }

        [Test]
        public void EqualityTests()
        {
            Assert.AreNotSame(new LibVLC("--no-audio"), new LibVLC("--no-audio"));
        }

        [Test]
        public void Categories()
        {
            var md1 = _libVLC.MediaDiscoverers(MediaDiscovererCategory.Devices);
            var md2 = _libVLC.MediaDiscoverers(MediaDiscovererCategory.Lan);
            var md3 = _libVLC.MediaDiscoverers(MediaDiscovererCategory.Localdirs);
        }

        [Test]
        public void SetLogFile()
        {
            var path = Path.GetTempFileName();
            _libVLC.SetLogFile(path);
            _libVLC.CloseLogFile();
            var logs = File.ReadAllText(path);
            Assert.True(logs.StartsWith("VLC media player"));
        }

        [Test]
        public void DisposeLibVLC()
        {
            _libVLC.SetDialogHandlers((dialog, title, text, defaultUsername, askStore, token) => Task.CompletedTask,
                (dialog, title, text, type, cancelText, firstActionText, secondActonText, token) => Task.CompletedTask,
                (dialog, title, text, indeterminate, position, cancelText, token) => Task.CompletedTask,
                (dialog, position, text) => Task.CompletedTask);

            Assert.IsTrue(_libVLC.DialogHandlersSet);

            _libVLC.Dispose();

            Assert.AreEqual(IntPtr.Zero, _libVLC.NativeReference);
            Assert.IsFalse(_libVLC.DialogHandlersSet);
        }

        [Test]
        public void DisposeLibVLCIsIdempotent()
        {
            _libVLC.Dispose();
            _libVLC.Dispose();

            Assert.That(_libVLC.NativeReference, Is.EqualTo(IntPtr.Zero));
        }

        [Test]
        public void LibVLCVersion()
        {
            Assert.True(_libVLC.Version.StartsWith("4"));
        }

        [Test]
        public void LibVLCChangeset()
        {
            Assert.IsNotNull(_libVLC.Changeset);
        }
    }
}
