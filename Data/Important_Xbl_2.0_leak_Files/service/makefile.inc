!include $(INETROOT)\build\makefile.inc

XonBdkHResult.cs: TransformXml.js $(XONEXTPATH)\SCS\$(SCS_SDK)\inc\BdkError.xml XonBdkErrorAutoGen.xsl
    @
    cscript /e:jscript /nologo TransformXml.js $(XONEXTPATH)\SCS\$(SCS_SDK)\inc\BdkError.xml XonBdkErrorAutoGen.xsl $@ & \
    if errorlevel 1 echo NMAKE : TransformXml.js: error transforming $@

