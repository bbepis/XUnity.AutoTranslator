#if MANAGED

using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using UnityEngine;
using XUnity.AutoTranslator.Plugin.Core.Configuration;
using XUnity.AutoTranslator.Plugin.Core.Extensions;
using XUnity.AutoTranslator.Plugin.Core.Hooks;
using XUnity.AutoTranslator.Plugin.Core.Hooks.TextMeshPro;
using XUnity.Common.Logging;
using XUnity.Common.Utilities;

namespace XUnity.AutoTranslator.Plugin.Core.Hooks
{
   internal static class IMGUIPluginTranslationHooks
   {
      private static HashSet<MethodInfo> HandledMethods = new HashSet<MethodInfo>();
      private static HashSet<MethodInfo> HookedMethods = new HashSet<MethodInfo>();

      public static void HookIfConfigured( GUI.WindowFunction function )
      {
         if( AutoTranslationPlugin.Current.PluginTextCaches.Count == 0 ) return;

         HookIfConfigured( IMGUIWindowFunctions.GetPluginFunction( function ).Method );
      }

      public static void ResetHandledForAllInAssembly( Assembly assembly )
      {
         HandledMethods.RemoveWhere( x => x.DeclaringType.Assembly.Equals( assembly ) );
      }

      public static void HookIfConfigured( MethodInfo method )
      {
         if( !HandledMethods.Contains( method ) )
         {
            HandledMethods.Add( method );

            if( !HookedMethods.Contains( method ) )
            {
               var methodName = method.DeclaringType.FullName.ToString() + "." + method.Name;
               try
               {
                  var assembly = method.DeclaringType.Assembly;
                  if( !AutoTranslationPlugin.Current.PluginTextCaches.TryGetValue( assembly.GetName().Name, out var cache ) )
                  {
                     return;
                  }

                  XuaLogger.AutoTranslator.Info( "Attempting to hook " + methodName + " to enable plugin specific translations." );

                  var translationCache = AutoTranslationPlugin.Current.TextCache.GetOrCreateCompositeCache( cache );

                  PluginCallbacks_Function_Hook.Register( method, translationCache );
                  try
                  {
                     HookingHelper.PatchType( typeof( PluginCallbacks_Function_Hook ), Settings.ForceMonoModHooks );

                     HookedMethods.Add( method );
                  }
                  finally
                  {
                     PluginCallbacks_Function_Hook.Clean();
                  }
               }
               catch( Exception e )
               {
                  XuaLogger.AutoTranslator.Error( e, "An error occurred while attempting to hook " + methodName + " to disable translation in window." );
               }
            }
         }
      }
   }

   internal static class PluginCallbacks_Function_Hook
   {
      private static readonly Dictionary<Assembly, IReadOnlyTextTranslationCache> _caches = new Dictionary<Assembly, IReadOnlyTextTranslationCache>();
      private static MethodInfo _nextMethod;

      public static void Register( MethodInfo method, IReadOnlyTextTranslationCache cache )
      {
         _nextMethod = method;

         var assembly = method?.DeclaringType?.Assembly;
         if( assembly != null )
         {
            _caches[ assembly ] = cache;
         }
      }

      public static void Clean()
      {
         _nextMethod = null;
      }

      internal static void RemoveCache( Assembly assembly )
      {
         if( assembly != null )
         {
            _caches.Remove( assembly );
         }
      }

      static bool Prepare( object instance )
      {
         return true;
      }

      static MethodBase TargetMethod( object instance )
      {
         return _nextMethod;
      }

      static void Prefix( MethodBase __originalMethod, out IReadOnlyTextTranslationCache __state )
      {
         __state = CallOrigin.TextCache;

         var assembly = __originalMethod?.DeclaringType?.Assembly;
         if( assembly != null && _caches.TryGetValue( assembly, out var cache ) )
         {
            CallOrigin.TextCache = cache;
         }
      }

      static void Finalizer( IReadOnlyTextTranslationCache __state )
      {
         CallOrigin.TextCache = __state;
      }
   }
}

#endif
