// 
// HResultAttributes.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// Xbox Online Service
//
// Attributes that get applied to the HResult struct when
// used from XblCore.dll.
//

using System;
using System.Xml;
using System.Runtime.InteropServices;
using System.Xml.Serialization;

namespace xonline.common.service
{
    /// <summary>
    /// You may be asking yourself why we are doing this?  Well...
    /// The reason is that we want to be able to use the HResult class
    /// by itself without pulling in the rest of the Xbox Live world.
    /// Specifically, the WireInfoAttribute class references Config.
    /// 
    /// This was done originally for Azure Hosted Services that use
    /// XblSamlToken (and HResult by reference), but separating this
    /// out may have other applications in the future.
    /// </summary>
    [ComVisible(false)]
    [XmlSchemaProvider("HResultSchema")]
    [WireInfo(SerializeAs = typeof(uint))]
    public partial struct HResult : IEquatable<HResult>, IXmlSerializable
    {
    }
}
