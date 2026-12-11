<xsl:stylesheet xmlns:xsl="http://www.w3.org/1999/XSL/Transform" version="1.0">
<xsl:output method="text"/>
<xsl:template match="/">

//
// XonBdkErrorAutoGen.cs
//
// Copyright (c) Microsoft Corporation. All Rights Reserved.
//
// This is an auto-generated file. Please don't modify directly.
//
// This file defines constants for all of the BDK errors returned by SCS APIs and
// indicates whether the error is retryable and includes the supplied description.
//
// It is generated from the BdkError.xml file contained in public\ext\xonline-ext\SCS\$(SCS_SDK)\inc.
//

using System;

namespace xonline.common.service
{

    public partial struct HResult
    {
     <xsl:for-each select="ErrorList/Error"><xsl:variable name="id" select="Identifier"/><xsl:variable name="hr" select="HRResult"/>   // <xsl:value-of select="Description"/>
        public const uint XONLINE_E_BILLING_<xsl:choose><xsl:when test="substring($id,1,12)='PROVISION_E_'"><xsl:value-of select="substring($id,13)"/></xsl:when><xsl:when test="$id='E_UNSUPPORTED_PAYMENT_INSTRUMENT'">UNSUPPORTED_PAYMENT_INSTRUMENT</xsl:when><xsl:otherwise><xsl:value-of select="substring($id,7)"/></xsl:otherwise></xsl:choose> = 0x8016<xsl:value-of select="substring($hr,7)"/>;

     </xsl:for-each>
    }
}
  </xsl:template>

<xsl:template name="cleanQuote">
<xsl:param name="string" select="''" />
        <xsl:choose>
                <xsl:when test="contains($string, '&quot;')">
                        <xsl:text /><xsl:value-of select="substring-before($string, '&quot;')" />\"<xsl:call-template name="cleanQuote"><xsl:with-param name="string" select="substring-after($string, '&quot;')" /></xsl:call-template><xsl:text />
                </xsl:when>
                <xsl:otherwise>
                        <xsl:text /><xsl:value-of select="$string" /><xsl:text />
                </xsl:otherwise>
        </xsl:choose>
</xsl:template>

</xsl:stylesheet>
