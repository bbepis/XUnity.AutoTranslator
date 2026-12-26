using Xunit;
using XUnity.AutoTranslator.Plugin.Core.Fonts;

namespace XUnity.AutoTranslator.Plugin.Core.Tests
{
   public class TextMeshProMaterialHelperTests
   {
      [Fact]
      public void ReturnsFalseWhenPrimaryAtlasMatches()
      {
         var atlas = new object();
         Assert.False( TextMeshProMaterialHelper.ShouldAdaptAtlasTexture( atlas, atlas, null ) );
      }

      [Fact]
      public void ReturnsFalseWhenSecondaryMultiAtlasMatches()
      {
         var primaryAtlas = new object();
         var secondaryAtlas = new object();
         Assert.False( TextMeshProMaterialHelper.ShouldAdaptAtlasTexture( secondaryAtlas, primaryAtlas, new[] { primaryAtlas, secondaryAtlas } ) );
      }

      [Fact]
      public void ReturnsTrueWhenAtlasDiffersFromFontAtlases()
      {
         var originalAtlas = new object();
         var customAtlas = new object();
         var customAtlas2 = new object();
         Assert.True( TextMeshProMaterialHelper.ShouldAdaptAtlasTexture( originalAtlas, customAtlas, new[] { customAtlas, customAtlas2 } ) );
      }

      [Fact]
      public void ReturnsFalseWhenTexturesAreNull()
      {
         var atlas = new object();
         Assert.False( TextMeshProMaterialHelper.ShouldAdaptAtlasTexture( null, atlas, null ) );
         Assert.False( TextMeshProMaterialHelper.ShouldAdaptAtlasTexture( atlas, null, null ) );
      }
   }
}
