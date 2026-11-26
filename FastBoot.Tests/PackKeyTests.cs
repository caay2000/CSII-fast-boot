using FastBoot.Core;
using Xunit;

namespace FastBoot.Tests
{
    public class PackKeyTests
    {
        [Fact]
        public void PlatformIdWins()
        {
            Assert.Equal("pdx:12345", PackKey.Of("ParadoxMods", "12345", "C:/x/pdx_mods/999_2/a.cok"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("0")]
        public void WithoutPlatformIdTheParadoxFolderGivesTheId(string platformId)
        {
            Assert.Equal("pdx:130907", PackKey.Of("ParadoxMods", platformId, @"C:\Users\u\.cache\Mods\pdx_mods\130907_1\NewShipyard.cok"));
        }

        [Fact]
        public void LocalModsFolderGivesItsName()
        {
            Assert.Equal("local:MyPack", PackKey.Of("User", null, "C:/Users/u/AppData/LocalLow/Colossal Order/Cities Skylines II/Mods/MyPack/a.Prefab"));
        }

        [Fact]
        public void GameDatabaseIsGame()
        {
            Assert.Equal("game", PackKey.Of("Game", null, "Content/Game/a.Prefab"));
        }

        [Fact]
        public void OtherwiseTheDatabaseName()
        {
            Assert.Equal("EAI", PackKey.Of("EAI", null, "C:/x/y.Prefab"));
            Assert.Equal("unknown", PackKey.Of(null, null, null));
        }
    }
}
