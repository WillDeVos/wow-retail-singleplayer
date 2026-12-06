namespace Renci.SshNet.Common
{
    // Test doubles keep this project offline and independent of real SSH.NET sessions.
    public sealed class SshAuthenticationException(string message):Exception(message) { }
    public sealed class SshHostKeyException(string message):Exception(message) { }
    public sealed class SshOperationTimeoutException(string message):Exception(message) { }
    public sealed class SshConnectionException(string message):Exception(message) { }
    public sealed class SshException(string message):Exception(message) { }
}

namespace WoWRetailLauncher.SshFailureTests
{
    using System.IO;
    using System.Net.Sockets;
    using WoWRetailLauncher.Services;
    using Renci.SshNet.Common;

    internal static class Program
    {
        private static int _checks;
        private static readonly string Marker="secret-marker-user@private-host-C:\\Users\\private\\id_ed25519";

        private static void Check(bool condition,string name)
        {
            _checks++;
            if(!condition) throw new InvalidOperationException("R175_TEST_FAILED:"+name);
        }

        private static void Expect(Exception error,string expectedCode,string name)
        {
            var notice=SshFailureSummary.Describe(error);
            Check(notice.Code==expectedCode,name+"_code");
            Check(!notice.Guidance.Contains(Marker,StringComparison.OrdinalIgnoreCase),name+"_marker_not_exposed");
            Check(!notice.Guidance.Contains(error.Message,StringComparison.Ordinal),name+"_message_not_exposed");
            Check(!notice.Guidance.Contains("private-host",StringComparison.OrdinalIgnoreCase),name+"_endpoint_not_exposed");
        }

        public static int Main()
        {
            Expect(new SshAuthenticationException(Marker),"SSH_AUTH_REJECTED","authentication");
            Expect(new SshHostKeyException(Marker),"SSH_IDENTITY_UNVERIFIED","host_key");
            Expect(new SshOperationTimeoutException(Marker),"SSH_TIMEOUT","ssh_timeout");
            Expect(new TimeoutException(Marker),"SSH_TIMEOUT","timeout");
            Expect(new IOException(Marker,new SocketException((int)SocketError.TimedOut)),"SSH_UNREACHABLE","nested_socket");
            Expect(new FileNotFoundException(Marker),"SSH_KEY_MISSING","key_missing");
            Expect(new UnauthorizedAccessException(Marker),"SSH_KEY_ACCESS","key_access");
            Expect(new SshConnectionException(Marker),"SSH_CONNECTION_FAILED","connection");
            Expect(new InvalidOperationException(Marker),"SSH_SETUP_REVIEW","preflight");
            Expect(new OperationCanceledException(Marker),"SSH_CANCELLED","cancel");
            Expect(new Exception(Marker),"SSH_FAILED","unknown");
            Expect(new IOException("outer",new SshAuthenticationException(Marker)),"SSH_AUTH_REJECTED","nested_auth");
            Console.WriteLine($"R175_SSH_ERROR_SUMMARY_PASS checks={_checks} synthetic=true network=false secrets_emitted=false");
            return 0;
        }
    }
}
