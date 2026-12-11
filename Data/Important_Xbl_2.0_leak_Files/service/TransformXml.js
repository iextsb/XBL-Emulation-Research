if (WScript.Arguments.length < 1)
{
  throw new Error("No config instances XML filename specified (parameter 1)");
}

if (WScript.Arguments.length < 1)
{
  throw new Error("No transform XSL filename specified (parameter 2)");
}

if (WScript.Arguments.length < 3)
{
  throw new Error("No output filename specified (parameter 3)");
}


main();

///////////////////////
// Entry method
///////////////////////
function main()
{
  var szSourceXmlFilename = WScript.Arguments(0);
  var szSourceXslFilename = WScript.Arguments(1);
  var szOutputHeaderFilename = WScript.Arguments(2);

  transformXML(szSourceXmlFilename, szSourceXslFilename, szOutputHeaderFilename);
}

///////////////////////////////////////////
// Methods to do XML transformations
///////////////////////////////////////////
function transformXML(szXML, szXSL, szFilename)
{
  szContents = performXMLTransformation(szXML, szXSL);

  writeFile(szFilename, szContents);
}

function performXMLTransformation(szXML, szXSL)
{
  var objXML = WScript.CreateObject("Microsoft.XMLDOM");
  var objXSL = WScript.CreateObject("Microsoft.XMLDOM");

  objXML.async = false;
  objXSL.async = false;

  objXML.load(szXML);

  if (objXML.parseError.errorCode != 0)
  {
    throw new Error("Error parsing XML document: " + szXML);
  }

  objXSL.load(szXSL);
  if (objXSL.parseError.errorCode != 0)
  {
    throw new Error("Error parsing XSL document: " + szXSL);
  }

  var szContents = objXML.transformNode(objXSL);

  // Only need following line if generating XML. Make sure the XSLTs have <xsl:output method="text"/> defined
  //szContents = szContents.substring(szContents.indexOf("?>") + 2);

  return szContents;
}

function writeFile(szFilename, szContents)
{
  var fso = WScript.CreateObject("Scripting.FileSystemObject");
  var f1 = fso.CreateTextFile(szFilename, true, false);

  f1.Write(szContents);

  f1.Close();
}
