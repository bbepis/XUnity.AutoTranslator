using System;
using System.Collections;
using UnityEngine;
using XUnity.Common.Utilities;

namespace XUnity.AutoTranslator.Plugin.Core.Fonts
{
   internal static class TextMeshProMaterialHelper
   {
      private const string MainTexProperty = "_MainTex";
      private const string TextureHeightProperty = "_TextureHeight";
      private const string TextureWidthProperty = "_TextureWidth";
      private const string GradientScaleProperty = "_GradientScale";
      private const string WeightNormalProperty = "_WeightNormal";
      private const string WeightBoldProperty = "_WeightBold";

      private static readonly WeakDictionary<Material, WeakDictionary<Material, Material>> _AdaptedMaterials =
         new WeakDictionary<Material, WeakDictionary<Material, Material>>();

      public static Material GetOrCreateAdaptedMaterial( Material sourceMaterial, Material fontMaterial )
      {
         return GetOrCreateAdaptedMaterial( sourceMaterial, fontMaterial, out _ );
      }

      public static Material GetOrCreateAdaptedMaterial( Material sourceMaterial, Material fontMaterial, out bool created )
      {
         created = false;

         if( !IsMaterialAlive( sourceMaterial ) || !IsMaterialAlive( fontMaterial ) )
         {
            return sourceMaterial;
         }

         if( UnityObjectReferenceComparer.Default.Equals( sourceMaterial, fontMaterial ) )
         {
            return sourceMaterial;
         }

         var fontTex = fontMaterial.HasProperty( MainTexProperty ) ? fontMaterial.GetTexture( MainTexProperty ) : null;

         if( !_AdaptedMaterials.TryGetValue( sourceMaterial, out var copiesByFontMaterial ) )
         {
            copiesByFontMaterial = new WeakDictionary<Material, Material>();
            _AdaptedMaterials[ sourceMaterial ] = copiesByFontMaterial;
         }

         if( copiesByFontMaterial.TryGetValue( fontMaterial, out var copyMaterial ) && IsMaterialAlive( copyMaterial ) )
         {
            var copyTex = copyMaterial.HasProperty( MainTexProperty ) ? copyMaterial.GetTexture( MainTexProperty ) : null;
            if( fontTex == null || UnityObjectReferenceComparer.Default.Equals( copyTex, fontTex ) )
            {
               return copyMaterial;
            }
         }

         copyMaterial = UnityEngine.Object.Instantiate( sourceMaterial );
         copyMaterial.hideFlags = HideFlags.HideAndDontSave;
         CopyFontAtlasProperties( copyMaterial, fontMaterial );
         copiesByFontMaterial[ fontMaterial ] = copyMaterial;
         created = true;
         return copyMaterial;
      }

      public static Material AdaptMaterialForText( Component tmpText, Material incomingMaterial )
      {
         if( tmpText == null || !IsMaterialAlive( incomingMaterial ) )
         {
            return incomingMaterial;
         }

         try
         {
            var font = tmpText.GetType().CachedProperty( "font" )?.Get( tmpText );
            if( font == null )
            {
               return incomingMaterial;
            }

            var fontMaterial = GetFontAssetMaterial( font );
            if( !IsMaterialAlive( fontMaterial ) )
            {
               return incomingMaterial;
            }

            if( UnityObjectReferenceComparer.Default.Equals( incomingMaterial, fontMaterial ) )
            {
               return incomingMaterial;
            }

            if( !incomingMaterial.HasProperty( MainTexProperty )
               || !fontMaterial.HasProperty( MainTexProperty )
               || !incomingMaterial.HasProperty( GradientScaleProperty )
               || !fontMaterial.HasProperty( GradientScaleProperty ) )
            {
               return incomingMaterial;
            }

            var incomingTex = incomingMaterial.GetTexture( MainTexProperty );
            var fontTex = fontMaterial.GetTexture( MainTexProperty );
            var atlasTextures = GetFontAtlasTextures( font );

            if( !ShouldAdaptAtlasTexture( incomingTex, fontTex, atlasTextures ) )
            {
               return incomingMaterial;
            }

            return GetOrCreateAdaptedMaterial( incomingMaterial, fontMaterial );
         }
         catch
         {
            return incomingMaterial;
         }
      }

      internal static bool ShouldAdaptAtlasTexture( object incomingTexture, object primaryFontTexture, IEnumerable additionalFontTextures )
      {
         if( incomingTexture == null || primaryFontTexture == null )
         {
            return false;
         }

         if( AreSameObject( incomingTexture, primaryFontTexture ) )
         {
            return false;
         }

         if( additionalFontTextures != null )
         {
            foreach( var tex in additionalFontTextures )
            {
               if( tex != null && AreSameObject( incomingTexture, tex ) )
               {
                  return false;
               }
            }
         }

         return true;
      }

      private static bool AreSameObject( object left, object right )
      {
         if( ReferenceEquals( left, right ) )
         {
            return true;
         }

         return UnityObjectReferenceComparer.Default.Equals( left, right );
      }

      private static Material GetFontAssetMaterial( object fontAsset )
      {
         var fontType = fontAsset.GetType();
         var prop = fontType.CachedProperty( "material" );
         if( prop != null )
         {
            return prop.Get( fontAsset ) as Material;
         }

         var field = fontType.CachedField( "material" );
         return field?.Get( fontAsset ) as Material;
      }

      private static IEnumerable GetFontAtlasTextures( object fontAsset )
      {
         var fontType = fontAsset.GetType();
         var prop = fontType.CachedProperty( "atlasTextures" );
         if( prop != null )
         {
            return prop.Get( fontAsset ) as IEnumerable;
         }

         var field = fontType.CachedField( "m_AtlasTextures" );
         return field?.Get( fontAsset ) as IEnumerable;
      }

      private static void CopyFontAtlasProperties( Material target, Material source )
      {
         if( target.HasProperty( MainTexProperty ) && source.HasProperty( MainTexProperty ) )
         {
            target.SetTexture( MainTexProperty, source.GetTexture( MainTexProperty ) );
         }

         CopyFloatIfPresent( target, source, TextureHeightProperty );
         CopyFloatIfPresent( target, source, TextureWidthProperty );
         CopyFloatIfPresent( target, source, GradientScaleProperty );
         CopyFloatIfPresent( target, source, WeightNormalProperty );
         CopyFloatIfPresent( target, source, WeightBoldProperty );
      }

      private static void CopyFloatIfPresent( Material target, Material source, string propertyName )
      {
         if( target.HasProperty( propertyName ) && source.HasProperty( propertyName ) )
         {
            target.SetFloat( propertyName, source.GetFloat( propertyName ) );
         }
      }

      private static bool IsMaterialAlive( Material material )
      {
#if IL2CPP
         return material != null && material.m_CachedPtr != IntPtr.Zero;
#else
         return material != null;
#endif
      }
   }
}
