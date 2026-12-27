using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using Xunit;
using XUnity.AutoTranslator.Plugin.Core.Configuration;
using XUnity.AutoTranslator.Plugin.Core.Parsing;
using XUnity.AutoTranslator.Plugin.Utilities;

namespace XUnity.AutoTranslator.Plugin.Core.Tests
{
   public class PluginSpecificReloadTests
   {
      private static readonly MethodInfo LoadKeyValuePairsMethod = typeof( TextTranslationCache ).GetMethod(
         "LoadTranslationsInKeyValuePairs",
         BindingFlags.Instance | BindingFlags.NonPublic );

      private static readonly string[] ClearableFieldNames = new[]
      {
         "_registeredRegexes",
         "_defaultRegexes",
         "_translations",
         "_reverseTranslations",
         "_partialTranslations",
         "_tokenTranslations",
         "_reverseTokenTranslations",
         "_registeredSplitterRegexes",
         "_splitterRegexes",
         "_scopedTranslations",
         "_failedRegexLookups"
      };

      private static AutoTranslationPlugin CreatePlugin( TextTranslationCache globalCache )
      {
         var plugin = (AutoTranslationPlugin)FormatterServices.GetUninitializedObject( typeof( AutoTranslationPlugin ) );
         plugin.TextCache = globalCache;
         plugin.TranslationManager = new TranslationManager();
         var cachedKeysField = typeof( AutoTranslationPlugin ).GetField( "CachedKeys", BindingFlags.Instance | BindingFlags.NonPublic );
         cachedKeysField.SetValue( plugin, new Dictionary<string, UntranslatedText>( StringComparer.Ordinal ) );
         return plugin;
      }

      private static string ReloadTranslation( AutoTranslationPlugin plugin, object ui, string text, IReadOnlyTextTranslationCache cache )
      {
         return plugin.TryGetReloadedTranslation(
            ui,
            text,
            TranslationScopes.None,
            cache,
            _ => false,
            _ => true,
            _ => Settings.HandleRichText );
      }

      private static void LoadEntriesIntoCache( TextTranslationCache cache, IEnumerable<KeyValuePair<string, string>> entries, bool allowFallback, bool clearFirst )
      {
         if( clearFirst )
         {
            foreach( var fieldName in ClearableFieldNames )
            {
               var field = typeof( TextTranslationCache ).GetField( fieldName, BindingFlags.Instance | BindingFlags.NonPublic );
               var collection = field?.GetValue( cache );
               var clearMethod = collection?.GetType().GetMethod( "Clear" );
               clearMethod?.Invoke( collection, null );
            }
         }

         cache.AllowFallback = allowFallback;
         LoadKeyValuePairsMethod.Invoke( cache, new object[] { entries, "test.txt" } );
      }

      private static void WithTestSettings( Action action )
      {
         var prevGameLogTextPaths = Settings.GameLogTextPaths;
         var prevIgnoreTextStartingWith = Settings.IgnoreTextStartingWith;
         var prevEnableSilentMode = Settings.EnableSilentMode;
         var prevHandleRichText = Settings.HandleRichText;
         var prevFromLanguage = Settings.FromLanguage;
         var prevLanguage = Settings.Language;
         var prevWhitespace = Settings.FromLanguageUsesWhitespaceBetweenWords;
         var prevOutputUntranslatable = Settings.OutputUntranslatableText;
         var prevTemplateAll = Settings.TemplateAllNumberAway;
         var prevCacheParsed = Settings.CacheParsedTranslations;
         var prevCacheRegex = Settings.CacheRegexPatternResults;
         var prevMaxChars = Settings.MaxCharactersPerTranslation;
         var prevMaxRecursion = Settings.MaxTextParserRecursion;

         var prevRichTextParser = UnityTextParsers.RichTextParser;
         var prevRegexSplittingTextParser = UnityTextParsers.RegexSplittingTextParser;
         var prevGameLogTextParser = UnityTextParsers.GameLogTextParser;

         try
         {
            Settings.GameLogTextPaths = new HashSet<string>();
            Settings.IgnoreTextStartingWith = new string[ 0 ];
            Settings.EnableSilentMode = true;
            Settings.HandleRichText = false;
            Settings.FromLanguage = "en";
            Settings.Language = "ja";
            Settings.FromLanguageUsesWhitespaceBetweenWords = true;
            Settings.OutputUntranslatableText = false;
            Settings.TemplateAllNumberAway = false;
            Settings.CacheParsedTranslations = false;
            Settings.CacheRegexPatternResults = false;
            Settings.MaxCharactersPerTranslation = 200;
            Settings.MaxTextParserRecursion = 1;

            UnityTextParsers.Initialize();
            action();
         }
         finally
         {
            Settings.GameLogTextPaths = prevGameLogTextPaths;
            Settings.IgnoreTextStartingWith = prevIgnoreTextStartingWith;
            Settings.EnableSilentMode = prevEnableSilentMode;
            Settings.HandleRichText = prevHandleRichText;
            Settings.FromLanguage = prevFromLanguage;
            Settings.Language = prevLanguage;
            Settings.FromLanguageUsesWhitespaceBetweenWords = prevWhitespace;
            Settings.OutputUntranslatableText = prevOutputUntranslatable;
            Settings.TemplateAllNumberAway = prevTemplateAll;
            Settings.CacheParsedTranslations = prevCacheParsed;
            Settings.CacheRegexPatternResults = prevCacheRegex;
            Settings.MaxCharactersPerTranslation = prevMaxChars;
            Settings.MaxTextParserRecursion = prevMaxRecursion;

            UnityTextParsers.RichTextParser = prevRichTextParser;
            UnityTextParsers.RegexSplittingTextParser = prevRegexSplittingTextParser;
            UnityTextParsers.GameLogTextParser = prevGameLogTextParser;
         }
      }

      [Fact]
      public void ResolveTextCacheReturnsPluginCacheWhenPresentAndGlobalOtherwise()
      {
         WithTestSettings( () =>
         {
            var tempDir = new DirectoryInfo( Path.GetTempPath() );
            var globalCache = new TextTranslationCache( tempDir );
            var pluginCache = new TextTranslationCache( tempDir );
            var compositeCache = globalCache.GetOrCreateCompositeCache( pluginCache );
            var plugin = CreatePlugin( globalCache );

            Assert.Same( globalCache, plugin.ResolveTextCache( null ) );
            Assert.Same( globalCache, plugin.ResolveTextCache( new TextTranslationInfo() ) );
            Assert.Same( compositeCache, plugin.ResolveTextCache( new TextTranslationInfo { TextCache = compositeCache } ) );
         } );
      }

      [Fact]
      public void ReloadPrefersPluginOverrideAndPicksUpReloadedChanges()
      {
         WithTestSettings( () =>
         {
            var tempDir = new DirectoryInfo( Path.GetTempPath() );
            var globalCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( globalCache, new[] { new KeyValuePair<string, string>( "Hello", "GlobalHello" ) }, false, true );

            var pluginCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( pluginCache, new[] { new KeyValuePair<string, string>( "Hello", "PluginHello" ) }, true, true );

            var compositeCache = globalCache.GetOrCreateCompositeCache( pluginCache );
            var plugin = CreatePlugin( globalCache );
            var ui = new object();

            Assert.Equal( "PluginHello", ReloadTranslation( plugin, ui, "Hello", compositeCache ) );

            LoadEntriesIntoCache( pluginCache, new[] { new KeyValuePair<string, string>( "Hello", "UpdatedPluginHello" ) }, true, true );

            Assert.Equal( "UpdatedPluginHello", ReloadTranslation( plugin, ui, "Hello", compositeCache ) );
         } );
      }

      [Fact]
      public void ReloadAppliesPluginScopedSplitterRegex()
      {
         WithTestSettings( () =>
         {
            var tempDir = new DirectoryInfo( Path.GetTempPath() );
            var globalCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( globalCache, new[] { new KeyValuePair<string, string>( "Item", "GlobalItem" ) }, false, true );

            var pluginCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( pluginCache, new[] { new KeyValuePair<string, string>( "sr:\"^(?<p_i>Prefix: )(?<b>.+)$\"", "${p_i}${b}" ) }, true, true );

            var compositeCache = globalCache.GetOrCreateCompositeCache( pluginCache );
            var plugin = CreatePlugin( globalCache );
            var ui = new object();

            Assert.Equal( "Prefix: GlobalItem", ReloadTranslation( plugin, ui, "Prefix: Item", compositeCache ) );
            Assert.Null( ReloadTranslation( plugin, ui, "Prefix: Item", globalCache ) );
         } );
      }

      [Fact]
      public void ReloadAppliesPluginScopedRegexOverride()
      {
         WithTestSettings( () =>
         {
            var tempDir = new DirectoryInfo( Path.GetTempPath() );
            var globalCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( globalCache, new[] { new KeyValuePair<string, string>( "r:\"^Score: (\\d+)$\"", "Global $1" ) }, false, true );

            var pluginCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( pluginCache, new[] { new KeyValuePair<string, string>( "r:\"^Score: (\\d+)$\"", "Plugin $1" ) }, true, true );

            var compositeCache = globalCache.GetOrCreateCompositeCache( pluginCache );
            var plugin = CreatePlugin( globalCache );
            var ui = new object();

            Assert.Equal( "Plugin 42", ReloadTranslation( plugin, ui, "Score: 42", compositeCache ) );
         } );
      }

      [Fact]
      public void ReloadAppliesRichTextWithPluginOverride()
      {
         WithTestSettings( () =>
         {
            Settings.HandleRichText = true;
            var tempDir = new DirectoryInfo( Path.GetTempPath() );
            var globalCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( globalCache, new[] { new KeyValuePair<string, string>( "Hello", "GlobalHello" ) }, false, true );

            var pluginCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( pluginCache, new[] { new KeyValuePair<string, string>( "Hello", "PluginHello" ) }, true, true );

            var compositeCache = globalCache.GetOrCreateCompositeCache( pluginCache );
            var plugin = CreatePlugin( globalCache );
            var ui = new object();

            Assert.Equal( "<color=red>PluginHello</color>", ReloadTranslation( plugin, ui, "<color=red>Hello</color>", compositeCache ) );
            Assert.Equal( "<color=red>GlobalHello</color>", ReloadTranslation( plugin, ui, "<color=red>Hello</color>", globalCache ) );
         } );
      }

      [Fact]
      public void ReloadRespectsDisabledPluginFallbackAndGlobalFallbackWhenNoPluginCache()
      {
         WithTestSettings( () =>
         {
            var tempDir = new DirectoryInfo( Path.GetTempPath() );
            var globalCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( globalCache, new[] { new KeyValuePair<string, string>( "OnlyGlobal", "GlobalValue" ) }, false, true );

            var pluginCache = new TextTranslationCache( tempDir );
            LoadEntriesIntoCache( pluginCache, new[] { new KeyValuePair<string, string>( "Other", "PluginValue" ) }, false, true );

            var compositeCache = globalCache.GetOrCreateCompositeCache( pluginCache );
            var plugin = CreatePlugin( globalCache );
            var ui = new object();

            Assert.Null( ReloadTranslation( plugin, ui, "OnlyGlobal", compositeCache ) );
            Assert.Equal( "GlobalValue", ReloadTranslation( plugin, ui, "OnlyGlobal", globalCache ) );
         } );
      }
   }
}
