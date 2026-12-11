using System;
using System.IO;
using xonline.common.config;

namespace xonline.common.service
{
    public class AvatarManifest : WireData
    {
        // A note about byte ordering:
        // This structure is generally manipulated on an Xbox 360 and sent to
        // the service as a byte stream (varbinary(1000)). So integer members are
        // generally stored in the byte stream in big-endian format.

        // *********
        // XDK classes
        // *********

        // ARGB Color; 8-8-8-8 bit unsigned normalized integer components packed into
        // a 32 bit integer.  The normalized color is packed into 32 bits using 8 bit
        // unsigned, normalized integers for the alpha, red, green, and blue components.
        // The alpha component is stored in the most significant bits and the blue
        // component in the least significant bits (A8R8G8B8):
        // [32] aaaaaaaa rrrrrrrr gggggggg bbbbbbbb [0]
        public class XMCOLOR : WireData
        {
            // note: C# doesn't have unions, so we just keep the uint
            [WireInfo(BigEndian = false)]
            public uint c;
        }

        public enum XAVATAR_COMPONENT_MASK : ushort
        {
            None        = 0x0000,
            Head        = 0x0001,
            Body        = 0x0002,
            Hair        = 0x0004,
            Shirt       = 0x0008,
            Trousers    = 0x0010,
            Shoes       = 0x0020,
            Hat         = 0x0040,
            Gloves      = 0x0080,
            Glasses     = 0x0100,
            Wristwear   = 0x0200,
            Earrings    = 0x0400,
            Ring        = 0x0800,
            Carryable   = 0x1000,
            All         = 0x1FFF
        }

        public enum XAVATAR_COMPONENT
        {
             Head       =  0,
             Body       =  1,
             Hair       =  2,
             Shirt      =  3,
             Trousers   =  4,
             Shoes      =  5,
             Hat        =  6,
             Gloves     =  7,
             Glasses    =  8,
             Wristwear  =  9,
             Earrings   = 10,
             Ring       = 11,
             Carryable  = 12,
             Count      = 13,
             ForceDWORD = 0x7fffffff
        }

        public class XAVATAR_COMPONENT_INFO : WireData
        {
            [WireInfo(SerializeAs = typeof(Guid), BigEndian = true)]
            public AvatarAssetId            ModelAssetId;

            [WireInfo(BigEndian = true)]
            public ushort ComponentMask;

            public ushort padding;

            [WireInfo(ArraySize = 3)]
            public XMCOLOR[]                CustomColors = new XMCOLOR[3];
        }

        const int CONSOLE_ID_SIZE = 5;

        // *********
        // supporting enums and classes
        // *********

        // Scoped enumeration of blend shapes that can be applied to an 
        // avatar model after loading.
        public enum Shape_e
        {
            Chin = 0,
            Nose,
            Ear,
            Count
        };

        // Scoped enumeration of dynamic textures that can be applied to an
        // avatar model after loading.
        public enum Texture_e
        {
            Mouth = 0,
            Eye,
            EyeBrow,
            FacialHair,
            EyeShadow,
            SkinFeatures,
            Count
        };

        // Scoped enumeration of dynamic colors that can be applied to an
        // avatar model using pixel shader constants.
        public enum Color_e
        {
            Skin = 0,
            Hair,
            Mouth,
            Iris,
            EyeBrow,
            EyeShadow,
            FacialHair,
            SkinFeatures1,
            SkinFeatures2,
            Count
        };

        // A 2d scale, rotation, translation matrix representing the exact
        // placement of a dynamic texture on the avatar.
        public class TexturePlacement_c : WireData
        {
            [WireInfo(BigEndian = true)]
            public float                Scale;
            [WireInfo(BigEndian = true)]
            public float Rotation;
            [WireInfo(BigEndian = true, ArraySize = 2)]
            public float[]              Translation = new float[2];
        };

        // Structure defining a single replacement texture, including the
        // the asset to replace it with, and placement of the texture.
        public class ReplacementTexture_c : WireData
        {
            [WireInfo(SerializeAs = typeof(Guid), BigEndian = true)]
            public AvatarAssetId        TextureAssetId;
            public TexturePlacement_c   Placement;
        };

        // Structure defining a single blend-shape to be applied to the
        // asset after download.
        public class BlendShape_c : WireData
        {
            [WireInfo(SerializeAs = typeof(Guid), BigEndian = true)]
            public AvatarAssetId        BlendShapeAssetId;
        };

        // *********
        // the data
        // *********

        [WireInfo(BigEndian = true)]
        public uint Version;

        // Finally we begin the actual data members. First the weight and
        // height factors for the avatar. These will be applied to the 
        // skeleton to make it fatter/thinner and taller/shorter.
        [WireInfo(BigEndian = true)]
        public float                    WeightFactor;
        [WireInfo(BigEndian = true)]
        public float                    HeightFactor;

        // Next, identifiers for blend-shape assets that are be applied to
        // this model after it has downloaded. The order of this array
        // corresponds exactly to the Shape_e enumeration above.
        [WireInfo(ArraySize = (int)Shape_e.Count)]
        public BlendShape_c[]           BlendShapes = new BlendShape_c[(int)Shape_e.Count];
        
        // A list of replacement textures to be applied to the model after
        // it has downloaded, including the asset to replace it with, and
        // placement of that texture. The order of this array corresponds
        // exactly to the Texture_e enumeration above.
        [WireInfo(ArraySize = (int)Texture_e.Count)]
        public ReplacementTexture_c[]   ReplacementTextures = new ReplacementTexture_c[(int)Texture_e.Count];

        // A list of dynamic color attributes for the avatar model. These
        // are implemented as pixel shader constants. The order of this
        // array corresponds exactly to the Color_e enumeration above.
        [WireInfo(ArraySize = (int)Color_e.Count)]
        public XMCOLOR[]                DynamicColors = new XMCOLOR[(int)Color_e.Count];
        
        // Next the component info for the body and head components. These
        // must always be present, and so are listed here explicitly.
        public XAVATAR_COMPONENT_INFO   BodyComponentInfo;
        public XAVATAR_COMPONENT_INFO   HeadComponentInfo;

        // Next, the additional component info for all other assets to
        // be associated with the avatar, such as shirts, shoes, etc.
        [WireInfo(ArraySize = (int)XAVATAR_COMPONENT.Count)]
        public XAVATAR_COMPONENT_INFO[] ComponentInfo = new XAVATAR_COMPONENT_INFO[(int)XAVATAR_COMPONENT.Count];

        // Finally, an array of previous, exact assets that match
        // each component mask. These are used as fall-back assets
        // when we need to put an asset on to a slot, but don't
        // have a user selection to use. To avoid running out of
        // space in the manifest, we only store 4 components; the
        // exact components tracked are determined by whoever
        // first writes the manifest (but atm are shoes, trousers,
        // shirt and hair)
        [WireInfo(ArraySize = 4)]
        public XAVATAR_COMPONENT_INFO[] PreviousRequiredComponentInfo = new XAVATAR_COMPONENT_INFO[4];

        // We track the XUID of the manifest's owner so that during
        // asset retrieval we can figure out if we can read the
        // asset from the user's profile.  If there is no valid XUID,
        // we just fall back to our other methods of asset retrieval.
        [WireInfo(BigEndian = true)]
        public Puid                     OwnerXuid;

        // This is a runtime setting that we write into the manifest when
        // it is read locally.  This allows the avatar core to know if
        // the manifest is for a local user (even if they are not
        // signed in).
        [WireInfo(ArraySize = CONSOLE_ID_SIZE)]
        public byte[]                   SrcConsoleId;

        public static AvatarManifest Read(byte[] bytes)
        {
            if (bytes == null)
            {
                return null;
            }

            AvatarManifest manifest = new AvatarManifest();

            MemoryStream stream = new MemoryStream(bytes, false);

            manifest.ReadStream(stream);

            return manifest;
        }

        // When we're converting the manifest back to bytes, we need to serialize the data
        // to bytes, then pad it with 0 bytes to make the length correct (1000).
        public override void WriteStream(BinaryWriter binaryWriter)
        {
            long beginPosition = binaryWriter.BaseStream.Position;

            base.WriteStream(binaryWriter);

            while (binaryWriter.BaseStream.Position < beginPosition + XOn.XONLINE_MAX_SETTING_VALUE_BYTES)
            {
                binaryWriter.Write((byte)0);
            }

            if (binaryWriter.BaseStream.Position - beginPosition != XOn.XONLINE_MAX_SETTING_VALUE_BYTES)
            {
                throw new ApplicationException(string.Format("AvatarManifest serialized length is incorrect. Expected {0} bytes, length is {1} bytes", XOn.XONLINE_MAX_SETTING_VALUE_BYTES, binaryWriter.BaseStream.Position - beginPosition));
            }
        }

    }
}
