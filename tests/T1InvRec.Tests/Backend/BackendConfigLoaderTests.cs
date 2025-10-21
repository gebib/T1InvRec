using T1InvRec.Backend;

namespace T1InvRec.Tests.Backend;

public sealed class BackendConfigLoaderTests {
    [Fact] public void Load_UsesEnvUrlWhenSet() {
        var previous = Environment.GetEnvironmentVariable("T1INVREC_BACKEND_URL");
        try {
            Environment.SetEnvironmentVariable("T1INVREC_BACKEND_URL", "http://192.168.1.9:5055/");
            var settings = BackendConfigLoader.Load();
            Assert.Equal("http://192.168.1.9:5055", settings.BaseUrl);
        } finally {
            Environment.SetEnvironmentVariable("T1INVREC_BACKEND_URL", previous);
        }
    }

    [Fact] public void Load_HasDefaultWhenEnvCleared() {
        var previous = Environment.GetEnvironmentVariable("T1INVREC_BACKEND_URL");
        try {
            Environment.SetEnvironmentVariable("T1INVREC_BACKEND_URL", null);
            var settings = BackendConfigLoader.Load();
            Assert.False(string.IsNullOrWhiteSpace(settings.BaseUrl));
            Assert.StartsWith("http", settings.BaseUrl, StringComparison.OrdinalIgnoreCase);
        } finally {
            Environment.SetEnvironmentVariable("T1INVREC_BACKEND_URL", previous);
        }
    }
}
