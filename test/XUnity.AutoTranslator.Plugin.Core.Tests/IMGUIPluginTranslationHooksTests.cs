using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;
using XUnity.AutoTranslator.Plugin.Core.Hooks;
using XUnity.AutoTranslator.Plugin.Core.Parsing;

namespace XUnity.AutoTranslator.Plugin.Core.Tests
{
   public class IMGUIPluginTranslationHooksTests
   {
      private class StubTranslationCache : IReadOnlyTextTranslationCache
      {
         public bool AllowGeneratingNewTranslations => false;

         public bool AllowFallback => true;

         public bool IsTranslatable( string text, bool isToken, int scope ) => false;

         public bool IsPartial( string text, int scope ) => false;

         public bool TryGetTranslation( UntranslatedText key, bool allowRegex, bool allowToken, int scope, out string value )
         {
            value = null;
            return false;
         }

         public bool TryGetTranslationSplitter( string text, int scope, out Match match, out RegexTranslationSplitter splitter )
         {
            match = null;
            splitter = null;
            return false;
         }
      }

      private static void DummyCallback()
      {
      }

      private static void InvokePrefix( MethodBase originalMethod, out IReadOnlyTextTranslationCache state )
      {
         const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
         var args = new object[] { originalMethod, null };
         typeof( PluginCallbacks_Function_Hook ).GetMethod( "Prefix", flags ).Invoke( null, args );
         state = (IReadOnlyTextTranslationCache)args[ 1 ];
      }

      private static void InvokeFinalizer( IReadOnlyTextTranslationCache state )
      {
         const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
         typeof( PluginCallbacks_Function_Hook ).GetMethod( "Finalizer", flags ).Invoke( null, new object[] { state } );
      }

      [Fact]
      public void PluginCallbacks_Function_Hook_IsolatesCachesPerAssembly()
      {
         var methodA = typeof( IMGUIPluginTranslationHooksTests ).GetMethod( nameof( DummyCallback ), BindingFlags.NonPublic | BindingFlags.Static );
         var methodB = typeof( CallOrigin ).GetMethod( nameof( CallOrigin.GetTextCache ), BindingFlags.NonPublic | BindingFlags.Static );

         Assert.NotEqual( methodA.DeclaringType.Assembly, methodB.DeclaringType.Assembly );

         var cacheA = new StubTranslationCache();
         var cacheB = new StubTranslationCache();

         PluginCallbacks_Function_Hook.Register( methodA, cacheA );
         PluginCallbacks_Function_Hook.Clean();
         PluginCallbacks_Function_Hook.Register( methodB, cacheB );
         PluginCallbacks_Function_Hook.Clean();

         try
         {
            InvokePrefix( methodA, out var stateA );
            Assert.Same( cacheA, CallOrigin.TextCache );
            InvokeFinalizer( stateA );
            Assert.Null( CallOrigin.TextCache );

            InvokePrefix( methodB, out var stateB );
            Assert.Same( cacheB, CallOrigin.TextCache );
            InvokeFinalizer( stateB );
            Assert.Null( CallOrigin.TextCache );
         }
         finally
         {
            CallOrigin.TextCache = null;
            PluginCallbacks_Function_Hook.RemoveCache( methodA.DeclaringType.Assembly );
            PluginCallbacks_Function_Hook.RemoveCache( methodB.DeclaringType.Assembly );
         }
      }

      [Fact]
      public void PluginCallbacks_Function_Hook_RestoresOuterCacheOnNestedCalls()
      {
         var methodA = typeof( IMGUIPluginTranslationHooksTests ).GetMethod( nameof( DummyCallback ), BindingFlags.NonPublic | BindingFlags.Static );
         var methodB = typeof( CallOrigin ).GetMethod( nameof( CallOrigin.GetTextCache ), BindingFlags.NonPublic | BindingFlags.Static );

         var cacheA = new StubTranslationCache();
         var cacheB = new StubTranslationCache();

         PluginCallbacks_Function_Hook.Register( methodA, cacheA );
         PluginCallbacks_Function_Hook.Clean();
         PluginCallbacks_Function_Hook.Register( methodB, cacheB );
         PluginCallbacks_Function_Hook.Clean();

         try
         {
            InvokePrefix( methodA, out var outerState );
            Assert.Same( cacheA, CallOrigin.TextCache );

            InvokePrefix( methodB, out var innerState );
            Assert.Same( cacheB, CallOrigin.TextCache );

            InvokeFinalizer( innerState );
            Assert.Same( cacheA, CallOrigin.TextCache );

            InvokeFinalizer( outerState );
            Assert.Null( CallOrigin.TextCache );
         }
         finally
         {
            CallOrigin.TextCache = null;
            PluginCallbacks_Function_Hook.RemoveCache( methodA.DeclaringType.Assembly );
            PluginCallbacks_Function_Hook.RemoveCache( methodB.DeclaringType.Assembly );
         }
      }

      [Fact]
      public void PluginCallbacks_Function_Hook_LeavesCacheUnchangedForUnregisteredAssembly()
      {
         var unregisteredMethod = typeof( string ).GetMethod( nameof( string.IsNullOrEmpty ) );
         var existingCache = new StubTranslationCache();
         CallOrigin.TextCache = existingCache;

         try
         {
            InvokePrefix( unregisteredMethod, out var state );
            Assert.Same( existingCache, CallOrigin.TextCache );

            InvokeFinalizer( state );
            Assert.Same( existingCache, CallOrigin.TextCache );
         }
         finally
         {
            CallOrigin.TextCache = null;
         }
      }
   }
}
