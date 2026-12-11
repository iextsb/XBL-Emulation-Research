using System;
using System.Collections;
using System.IO;
using System.Xml;

namespace ServerTestFramework.STFTools.ConfigFiles
{
	/// <summary>
	/// Represents a mapping from an XML Offer file to the database entry it should
	/// correspond to.
	/// </summary>
    public class XmlOfferMap {
        ArrayList tests;
        Hashtable maps;


		/// <summary>
		/// Generate an XmlOfferMap, which will contain a parsed version of the map file.
		/// </summary>
		/// <param name="filename">Path to the offer map file.</param>
        public XmlOfferMap(string filename) {
            tests = new ArrayList();
            maps = new Hashtable();

            //Preprocess--grab the entire offer map and store it in a structure.
            StreamReader offerMapStream = File.OpenText(filename);
            String line;
            line = offerMapStream.ReadLine();
            while (line != null) {
                if (line.StartsWith("MAPDEFINITION")) { //this is a mapping of xpath, followed by
                                                       //string number pairs.  It is a simple conversion of 
													   //string to number, as is required by some offer fields.
                    string xpath = GetWord(line, 1);
                    Hashtable newMap = new Hashtable();
                    line = offerMapStream.ReadLine();
                    while (!line.StartsWith("END")) {
                        newMap.Add(GetWord(line,0), GetWord(line, 1));
                        line = offerMapStream.ReadLine();
                    }
                    line = offerMapStream.ReadLine();
                    maps.Add(xpath, newMap);
                    continue;
                }
                if (line.StartsWith("TABLE")) { //this is the start of a TableMapping--a table, followed by where all the
												//columns of that table map to in the offer file.
                    TableMapping newTest = new TableMapping(GetWord(line, 1));
                    ParseMultipleRowsInfo(offerMapStream, newTest, GetWord(line,2));

                    line = offerMapStream.ReadLine(); //we should now be reading the first map of
                                                      //Xpath to column name
                    while (!line.StartsWith("END")) {
                        if (line.StartsWith("CONSTANT") ||
                            line.StartsWith("MAP")) {
                            EntryMapping newMap = new EntryMapping(GetWord(line, 1), GetWord(line,2), GetWord(line,3));
                            newMap.flag = GetWord(line, 0);
                            newTest.dataMappings.Add(newMap);
                        } else if (!line.StartsWith("#")) {
                            EntryMapping newMap = new EntryMapping(GetWord(line, 0), GetWord(line,1), GetWord(line,2));
                            newTest.dataMappings.Add(newMap);
                        }
                        line = offerMapStream.ReadLine();
                    }
                    tests.Add(newTest);
                    line = offerMapStream.ReadLine();
                    continue;
                }
                if ((line.Equals("")) || (line.StartsWith("#"))) {
                    line = offerMapStream.ReadLine();
                    continue;
                }
                //if we get down here, we're parsing something we're not expecting.  Fail unhappily.
                Global.RO.Error("Unrecognized line:" + line);
                throw new Exception("Parse error in XmlOfferMap.cs: Unexpected data(neither comment, blank, nor recognized keyword");
            }
            offerMapStream.Close();
	}

		/// <summary>
		/// Parse the MANYROWS and ONEROW keywords.
		/// The MANYROWS keyword at the end of a table definition means that there will be
		/// multiple nodes that match the XPATH.  Each matching node corresponds to a separate
		/// row in the table.  A ONEROW keyword indicates that each field will be searched once,
		/// and matched against only one row in the database.
		/// </summary>
		/// <param name="offerMapStream">The offer map file</param>
		/// <param name="test">The table mapping to create</param>
		/// <param name="keyword">An optional keyword</param>
        private void ParseMultipleRowsInfo(StreamReader offerMapStream, TableMapping test, string keyword) {
            if (keyword.Equals("MANYROWS")) 
            {
                String line = offerMapStream.ReadLine();
                if (!line.StartsWith("LIST")) 
                {
                    throw new Exception("Parse error in XmlOfferMap.cs: Expecting LIST keyword after MANYROWS keyword");
                } 
                else 
                {
                    test.listQuery = GetWord(line, 1);
                    test.optionalTest = "";
                }
            } 
            else if (keyword.Equals("ONEROW")) 
            {
                test.listQuery = "";
                test.optionalTest = "";
 
            } 
            else if (keyword.Equals("OPTIONAL"))
            {
                test.listQuery = "";
                String line = offerMapStream.ReadLine();
                if (!line.StartsWith("TEST"))
                {
                    throw new Exception("Parse error in XmlOfferGapMap.cs: Expecting TEST keyword after OPTIONAL TABLE declared.");
                }
                else
                {
                    test.optionalTest = GetWord(line,1);
                }
            }
            else throw new Exception("Parse error in XmlOfferMap.cs: Table description must be MANYROWS, ONEROW or OPTIONAL");
        }

    
        //Get the num-th word in this line.  Words are separated by tabs, spaces, or newlines.
        public static string GetWord(string input, int num) {
            int curchar = 0;
            while (num > 0) {
                //skip a word
                while (!IsWhitespace(input[curchar])) {
                    curchar++;
                    if (curchar >= input.Length) {
                        Global.RO.Error("Error, attempt to read " + num  + " words, but line does not contain that many words.");
                        Global.RO.Error("Line text is:" + input);
                    }
                }
                //skip some spaces
                while (IsWhitespace(input[curchar])) {
                    curchar++;
                    if (curchar >= input.Length) {
                        Global.RO.Error("Error, attempt to read " + num  + " words, but line does not contain that many words.");
                        Global.RO.Error("Line text is:" + input);
                    }
                }
                num --;  //we've skipped a word.
            }
            int beginWord = curchar;
            while ((curchar < input.Length) && 
                   (!IsWhitespace(input[curchar]))) {
                curchar++;
            }
            return input.Substring(beginWord, curchar - beginWord);
        }

        public static bool IsWhitespace(char c) {
            return (c == ' ') || (c == '\n') || (c == '\t');
        }

		/// <summary>
		/// Combine the stored data of a map with the offer file to create a SELECT query.  This query should
		/// isolate a row in the database, and is expected to return precisely one entry.
		/// </summary>
		/// <param name="offer">The offer file to which this map will be applied.</param>
		/// <returns>An ArrayList of strings, each one SQL query that should return one row.</returns>
        public ArrayList CreateQueries(XmlOfferFile offer) {
            ArrayList queriesToReturn = new ArrayList();
            foreach (TableMapping test in tests) {
                // Skip over the table if the test node is set and the doesn't exist in the offer...
                if ((test.optionalTest.Equals(""))||(offer.ArbitraryXpath(test.optionalTest)!=null))
                {
                    if (test.listQuery.Equals("")) 
                    {
                        AddSingleQueryString(offer, test, queriesToReturn);
                    } 
                    else 
                    {
                        AddMultipleQueryStrings(offer, test, queriesToReturn);
                    }
                }
            }
            return queriesToReturn;
        }

        
		/// <summary>
		/// Given a table described by a MANYROWS keyword, add multiple SQL queries, one for each
		/// corresponding tag found in the offer file.  Add each of them to queriesToReturn.
		/// </summary>
		/// <param name="offer">Offer this map is appliped to.</param>
		/// <param name="test">Table being checked.</param>
		/// <param name="queriesToReturn">A list of queries that will have strings added.</param>
        public void AddMultipleQueryStrings(XmlOfferFile offer, TableMapping test, ArrayList queriesToReturn) {
            bool quiet = false;
            XmlNodeList offerNodes = offer.MultipleQuery(test.listQuery); //all nodes that match the
                                                                          //LIST xpath
            //go through each node, forming a query off of each.
            if (offerNodes.Count >= 100) {  //let's not go overboard.
                Global.RO.Warn("Over 100 queries generated for this MANYROWS command.  Suppressing query output.");
                quiet = true;
            }
            foreach (XmlNode node in offerNodes) {
                String query = "SELECT COUNT(*) FROM " + test.tableName + " WHERE ";
                bool firstClause = true;
                foreach (EntryMapping dataMap in test.dataMappings) {
                    if (!firstClause) {
                        query += " AND ";
                    }
                    query += GenerateOneWhereClause(offer, dataMap, node);
                    firstClause = false;
                }
                if (!quiet) {
                    Global.RO.Warn(query);
                }
                queriesToReturn.Add(query);                
            }
        }

        
		/// <summary>
		/// Given a ONEROW table description, add the SQL query string that would be used to verify
		/// this row is present in the DB.  Add the string to queriesToReturn.
		/// </summary>
		/// <param name="offer">Offer this map is appliped to.</param>
		/// <param name="test">Table being checked.</param>
		/// <param name="queriesToReturn">A list of queries that will have one string added.</param>
        public void AddSingleQueryString(XmlOfferFile offer, TableMapping test, ArrayList queriesToReturn) {
            String query = "SELECT COUNT(*) FROM " + test.tableName + " WHERE ";
            bool firstClause = true;
            foreach (EntryMapping dataMap in test.dataMappings) {
                if (!firstClause) {
                    query += " AND ";
                }
                query += GenerateOneWhereClause(offer, dataMap, null);
                firstClause = false;
            }
            Global.RO.Warn(query);
            queriesToReturn.Add(query);
        }

		/// <summary>
		/// Used when generating an SQL select query.  This iterates through all the fields that should
		/// be checked.  For each one it pulls the appropriate data out of the offer file, using the XPATH for
		/// that field.  It returns a boolean test to determine if the data in the db matches that of the offer file.
		/// </summary>
		/// <param name="offer">Offer this map is appliped to.</param>
		/// <param name="dataMap">A single instance of mapping one XPATH in the offer file to one field in the DB.</param>
		/// <param name="multipleQueryNode">If the table was defined using MANYROWS, the XPATH is taken relative to this node.</param>
		/// <returns>A string to be added to a where clause.  e.g. "bi_offer_id = 0xfffe07d100000001"</returns>
		public string GenerateOneWhereClause(XmlOfferFile offer, EntryMapping dataMap, XmlNode multipleQueryNode) {
            string whereClause = "";
            string expectedValue;

            //handle specific flags
            if (dataMap.flag.Equals("CONSTANT")) {
                expectedValue = dataMap.offerXmlXPATH;  //if constant, the XPATH is actually the value.
            } else if (multipleQueryNode != null) {
                //this means we want a relative XPATH, from a given node.
                expectedValue = offer.RelativeXpath(multipleQueryNode, dataMap.offerXmlXPATH).InnerXml;
            } else {
                //otherwise it's arbitrary, from the top.
                expectedValue = offer.ArbitraryXpath(dataMap.offerXmlXPATH).InnerXml;
            }
            if (dataMap.flag.Equals("MAP")) {
                if (maps[dataMap.offerXmlXPATH] == null) {
                    Global.RO.Warn("Warning:There is no MAPDEFINITION for the given xpath, " + dataMap.offerXmlXPATH);
                }
                expectedValue = (string) ((Hashtable) maps[dataMap.offerXmlXPATH])[expectedValue];
            }

            //handle datatype-specific issues
            if (dataMap.dataType.Equals("datetime")) {  //trim off everything from the dot onwards.
                //expectedValue = expectedValue.Substring(0, expectedValue.IndexOf('.'));
                DateTime dt = Convert.ToDateTime(expectedValue);
                expectedValue = dt.ToString("s");
            }

            whereClause += dataMap.columnName + " = ";
            if (dataMap.NeedsQuotes()) {
                whereClause += "\'" + expectedValue + "\'";
            } else {
                whereClause += expectedValue;
            }
            return whereClause;
        }

    }

	/// <summary>
	/// A mapping of the fields of one table with the XPATHs that locate those fields in an offer file.
	/// </summary>
	public class TableMapping {
        public string tableName;
        public ArrayList dataMappings;
        public string listQuery;  //this is optional.  If MANYROWS is used to define the table,
                                  //then we expect multiple tags of the same name.  This XPATH query
                                  //will select them all.  The data mappings will be relative,
                                  //unless they have a keyword STATIC
        public string optionalTest;  // Makes this Table optional.  Should be an xpath statement.  
                                     // If it returns NULL, it will skip the check on this table.

        public TableMapping(string tableName) {
            this.tableName = tableName;
            dataMappings = new ArrayList();
            listQuery = null; //must be set during parse.
            optionalTest = null;
        }
    }

	//a mapping of one particular field to one particular XPATH.
    public class EntryMapping {
        public string offerXmlXPATH;
        public string dataType;
        public string columnName;
        public string flag;

        public EntryMapping (string offerXmlXPATH, string dataType, string columnName) {
            this.offerXmlXPATH = offerXmlXPATH;
            this.dataType = dataType;
            this.columnName = columnName;
            this.flag = "";
        }
        //returns true if this data type needs quotes in the SQL query.
        public bool NeedsQuotes() {
            return (dataType.StartsWith("datetime")) ||
                (dataType.IndexOf("char") != -1);
        }
    }

}
