using System;
using System.Collections.Generic;
using ServerTestFramework.Utilities;

namespace ServerTestFramework
{
    /// <summary> Manages changing and searching for tags on a node or node tree. </summary>
    public class NodeTaggingData
    {
        private TestNode owner;
        private Dictionary<string, ValueSet> tags=new Dictionary<string, ValueSet>(StringComparer.InvariantCultureIgnoreCase);

        /// <summary> Represents a value of a tag. </summary>
        public class Value: IEquatable<Value>
        {
            public Value(string value)
            {
                initValue=value.Trim();
            }

            public Value(long value)
            {
                initValue=value.ToString();
            }

            public Value(bool value)
            {
                initValue=(value?"true":"false");
            }

            public bool Equals(Value other)
            {
                return initValue.ToLower().Equals(other.initValue.ToLower());
            }

            public long ToInteger()
            {
                try
                {
                    if (initValue.StartsWith("0x") || initValue.StartsWith("0X"))
                    {
                        return unchecked((long)Hexer.fromhex(initValue));
                    }

                    return long.Parse(initValue);
                }
                catch
                {}

                return 0;
            }

            public bool ToBool()
            {
                if (initValue.ToLower().Trim()=="true")
                {
                    return true;
                }

                return false;
            }

            public override string ToString()
            {
                return initValue;
            }

            private string initValue;
        }; //class Value

        /// <summary> A collection of values. </summary>
        public class ValueSet: List<Value> //A HashSet would be better, except Value is a reference type so we gain nothing by using it
        {
            //add all non-duplicates from another set into this set
            public void MergeFrom(ValueSet otherSet)
            {
                foreach (Value val in otherSet)
                {
                    MergeFrom(val);
                }
            }

            public void MergeFrom(Value otherVal)
            {
                if (!ContainsValue(otherVal))
                {
                    Add(otherVal);
                }
            }

            public bool ContainsValue(Value otherVal)
            {
                foreach (Value myVal in this)
                {
                    if (myVal.ToString().ToLower()==otherVal.ToString().ToLower())
                    {
                        return true;
                    }
                }

                return false;
            }
        }; //class ValueSet

        /// <summary> Constructs the list of tags and their values for a node. </summary>
        public NodeTaggingData(TestNode testNodeOwner)
        {
            owner=testNodeOwner;

            object []attr=owner.GetAttributes(typeof(TestTagAttribute));
            for (int i=0; i<attr.Length; ++i)
            {
                TestTagAttribute tta=(TestTagAttribute)attr[i];
                if (!tags.ContainsKey(tta.Tag))
                {
                    tags.Add(tta.Tag, new ValueSet());
                }

                foreach (string val in tta.Values)
                {
                    Value expVal=new Value(val);
                    tags[tta.Tag].MergeFrom(expVal);
                }
            }
        }

        /// <summary> Duplicates the tagging data and assigns a new owner to the duplicate. </summary>
        public NodeTaggingData Clone(TestNode newOwner)
        {
            NodeTaggingData newData=(NodeTaggingData)this.MemberwiseClone();

            //manually duplicate reference types that should not be shared
            newData.owner=newOwner;

            newData.tags=new Dictionary<string, ValueSet>(StringComparer.InvariantCultureIgnoreCase);
            foreach (string key in tags.Keys)
            {
                foreach (Value v in tags[key])
                {
                    newData.AddTagValue(key, v);
                }
            }

            return newData;
        }

#region Add tags and tag values

        /// <summary> Adds a new valueless tag. </summary>
        public void AddTag(string tag)
        {
            AddTagValue(tag, (string)null);
        }

        /// <summary> Adds a new value tag. </summary>
        public void AddTagValue(string tag, string values)
        {
            TestTagAttribute tta=new TestTagAttribute(tag+(values!=null?"="+values:""));

            if (!tags.ContainsKey(tta.Tag))
            {
                tags.Add(tta.Tag, new ValueSet());
            }

            foreach (string val in tta.Values)
            {
                AddTagValue(tta.Tag, new Value(val));
            }
        }

        /// <summary> Adds a new value tag. </summary>
        public void AddTagValue(string tag, Value value)
        {
            if (!tags.ContainsKey(tag))
            {
                tags.Add(tag, new ValueSet());
            }

            tags[tag].MergeFrom(value);
        }

#endregion //Add tags and tag values

#region Retrieve tags and tag values

        /// <summary> Returns a list of all tags and their values that are assigned directly to this node. </summary>
        public Dictionary<string, ValueSet> GetNodeTags()
        {
            return tags;
        }

        /// <summary> Returns a list of tags and their values in this node and all parent nodes. </summary>
        public Dictionary<string, ValueSet> GetAllTrunkTags()
        {
            Dictionary<string, ValueSet> combinedTags=new Dictionary<string, ValueSet>(StringComparer.InvariantCultureIgnoreCase);

            TestNode n=owner;
            while (n!=null)
            {
                Dictionary<string, ValueSet> nodeTags=n.TaggingData.GetNodeTags();
                foreach (string key in nodeTags.Keys)
                {
                    if (!combinedTags.ContainsKey(key))
                    {
                        combinedTags.Add(key, new ValueSet());
                    }

                    foreach (Value v in nodeTags[key])
                    {
                        combinedTags[key].MergeFrom(v);
                    }
                }

                n=n.Parent;
            }

            return combinedTags;
        }

        /// <summary> Returns a list of tags and their values in this node and all child nodes. </summary>
        public Dictionary<string, ValueSet> GetAllBranchTags()
        {
            Dictionary<string, ValueSet> combinedTags=new Dictionary<string, ValueSet>(StringComparer.InvariantCultureIgnoreCase);

            //copy us
            foreach (string key in tags.Keys)
            {
                combinedTags.Add(key, new ValueSet());

                foreach (Value v in tags[key])
                {
                    combinedTags[key].Add(v);
                }
            }

            //copy children
            foreach (TestNode child in owner.Children)
            {
                Dictionary<string, ValueSet> childTags=child.TaggingData.GetAllBranchTags();
                foreach (string key in childTags.Keys)
                {
                    if (!combinedTags.ContainsKey(key))
                    {
                        combinedTags.Add(key, new ValueSet());
                    }

                    foreach (Value v in childTags[key])
                    {
                        combinedTags[key].MergeFrom(v);
                    }
                }
            }

            return combinedTags;
        }

        /// <summary> Returns a list of tags and their values in this node, all parents, and all child nodes. </summary>
        public Dictionary<string, ValueSet> GetAllTreeTags()
        {
            Dictionary<string, ValueSet> combinedTags=GetAllBranchTags();
            Dictionary<string, ValueSet> parentTags=GetAllTrunkTags();

            foreach (string key in parentTags.Keys)
            {
                if (!combinedTags.ContainsKey(key))
                {
                    combinedTags.Add(key, new ValueSet());
                }

                foreach (Value v in parentTags[key])
                {
                    combinedTags[key].MergeFrom(v);
                }
            }

            return combinedTags;
        }

        /// <summary> Walks up the tree (including the current node) and returns the the nearest values for each type of tag. </summary>
        public Dictionary<string, ValueSet> GetNearestTrunkTags()
        {
            Dictionary<string, ValueSet> combinedTags=new Dictionary<string, ValueSet>(StringComparer.InvariantCultureIgnoreCase);

            TestNode n=owner;
            while (n!=null)
            {
                Dictionary<string, ValueSet> nodeTags=n.TaggingData.GetNodeTags();
                foreach (string key in nodeTags.Keys)
                {
                    if (!combinedTags.ContainsKey(key))
                    {
                        combinedTags.Add(key, new ValueSet());

                        foreach (Value v in nodeTags[key])
                        {
                            combinedTags[key].Add(v);
                        }
                    }
                }

                n=n.Parent;
            }

            return combinedTags;
        }

        /// <summary> Returns the values for a tag on a specific node. </summary>
        public ValueSet GetNodeValues(string tagName)
        {
            if (tags.ContainsKey(tagName))
            {
                return tags[tagName];
            }

            return new ValueSet();
        }

        /// <summary> Returns a list of values in this node and all parent nodes for a specific tag name. </summary>
        public ValueSet GetAllTrunkValues(string tagName)
        {
            ValueSet values=new ValueSet();

            TestNode n=owner;
            while (n!=null)
            {
                ValueSet nVals=n.TaggingData.GetNodeValues(tagName);
                foreach (Value v in nVals)
                {
                    values.MergeFrom(v);
                }

                n=n.Parent;
            }

            return values;
        }

        /// <summary> Walks up the tree (including the current node) and returns the values for the first occurance of a tag. </summary>
        public ValueSet GetNearestTrunkValues(string tagName)
        {
            TestNode n=owner;
            while (n!=null)
            {
                ValueSet nVals=n.TaggingData.GetNodeValues(tagName);
                if (nVals.Count!=0)
                {
                    return nVals;
                }

                n=n.Parent;
            }

            return new ValueSet();
        }

        /// <summary> Returns a list of values in this node and all child nodes for a specific tag name. </summary>
        public ValueSet GetAllBranchValues(string tagName)
        {
            ValueSet values=new ValueSet();

            Dictionary<string, ValueSet> childData=GetAllBranchTags();
            if (childData.ContainsKey(tagName))
            {
                return childData[tagName];
            }

            return new ValueSet();
        }

        /// <summary> Returns a list of values in this node, all parent nodes, and all child nodes for a specific tag name. </summary>
        public ValueSet GetAllTreeValues(string tagName)
        {
            ValueSet values=new ValueSet();

            Dictionary<string, ValueSet> childData=GetAllTreeTags();
            if (childData.ContainsKey(tagName))
            {
                return childData[tagName];
            }

            return new ValueSet();
        }

#endregion //Retrieve tags and tag values

#region Expressions

        /// <summary> Thrown when an expression is parsed that is not valid. </summary>
        public class InvalidExpressionException: System.Exception
        {
            public string BadExpression;
            public int BadCharacterStart;
            public int BadCharacterEnd;
            public string ErrorDescription;

            public InvalidExpressionException(string badExp, int badStart, int badEnd, string desc)
            {
                BadExpression=badExp;
                BadCharacterStart=badStart;
                BadCharacterEnd=badEnd;
                ErrorDescription=desc;
            }

            protected string GetBadExpressionPart()
            {
                if (BadExpression.Length==0)
                {
                    return "";
                }
                else if (BadCharacterEnd>BadCharacterStart && BadCharacterStart>=0 && BadCharacterEnd<=BadExpression.Length-1) //a valid range is set
                {
                    return BadExpression.Substring(BadCharacterStart, BadCharacterEnd-BadCharacterStart);
                }
                else //we know the start, have to guess on the rest
                {
                    int middle=BadCharacterStart;
                    if (middle<0)
                    {
                        middle=0;
                    }
                    else if (middle>BadExpression.Length-1)
                    {
                        middle=BadExpression.Length-1;
                    }

                    int start=middle-16;
                    if (start<0)
                    {
                        start=0;
                    }

                    int end=middle+16;
                    if (end>BadExpression.Length-1)
                    {
                        end=BadExpression.Length-1;
                    }

                    string s=BadExpression.Substring(start, middle-start);
                    s+="<HERE>";
                    s+=BadExpression.Substring(middle, end-middle);
                    return s;
                }
            }

            public override string Message
            {
                get { return "Error parsing at character "+BadCharacterStart+": "+ErrorDescription+"\nBad part:"+GetBadExpressionPart()+"\nFull Expression: "+BadExpression; }
            }
        }

        /// <summary> Thrown when an expression cannot be evaluated. </summary>
        public class ExpressionEvaluationException: InvalidExpressionException
        {
            public override string Message
            {
                get { return "Error evaluating at character "+BadCharacterStart+": "+ErrorDescription+"\nBad part:"+GetBadExpressionPart()+"\nFull Expression: "+BadExpression; }
            }

            public ExpressionEvaluationException(string badExp, int badStart, int badEnd, string desc): base(badExp, badStart, badEnd, desc)
            {
            }
        }

        public enum ExpressionType
        {
            Tags, //One or more tag names are stored in this
            Values, //Values represents the value of this expression
            BoolBinaryOperations, //Parameters are 1 or more expressions separated by Parameters.Length-1 Operators, all return bool
            BoolUnaryOperation, //Parameters[0] is an expression with Operator[0] applied, all bool
            TagsFunction, //this is a function call that returns one or more tag names
            ValuesFunction, //this is a function call that returns one or more values
            BoolFunction, //this is a function call that returns a bool
            Invalid
        };

        /// <summary> An expression that can be evaluated. </summary>
        public class Expression
        {
            private ExpressionType type=ExpressionType.Invalid;
            private Expression []parameters;
            private Delegate []Operations; //function delegates
            private string []Tags;
            private ValueSet Values;

            private string sourceString="";
            private int sourceStringStart;
            private int sourceStringEnd;

            //accessors
            public ExpressionType Type
            {
                get { return type; }
            }

            public Expression[] Parameters
            {
                get { return parameters; }
            }

            public string SourceString
            {
                get { return sourceString; }
            }

            public int SourceStringStart
            {
                get { return sourceStringStart; }
            }

            public int SourceStringEnd
            {
                get { return sourceStringEnd; }
            }

            //constructors
            public Expression(string str)
            {
                ParseExpressionSequence(str, 0, str.Length);
            }

            private Expression()
            {
            }

            //
            private void CopyFrom(Expression other)
            {
                type=other.Type;
                parameters=other.Parameters;
                Operations=other.Operations;
                Tags=other.Tags;
                Values=other.Values;

                sourceString=other.sourceString;
                sourceStringStart=other.sourceStringStart;
                sourceStringEnd=other.sourceStringEnd;
            }

            private void ParseExpressionSequence(string str, int start, int end)
            {
                sourceString=str;
                sourceStringStart=start;
                sourceStringEnd=end;

                //
                bool expressionNext=true; //whether the next piece must be an expression

                int pos=start;
                int chunkStart=start, chunkEnd=start;

                //parse it all into temporary lists
                List<Expression> workingParameters=new List<Expression>();
                List<Delegate> operations=new List<Delegate>();

                type=ExpressionType.BoolBinaryOperations; //will be this unless it's a single expression, which will override the type

                while (true)
                {
                    pos=chunkEnd; //continue after the last piece that was found

                    //grab a chunk
                    GetNextChunk(str, pos, end, out chunkStart, out chunkEnd);

                    //check if it's the end
                    if (chunkStart==chunkEnd)
                    {
                        if (!expressionNext)
                        {
                            break;
                        }
                        else
                        {
                            throw new InvalidExpressionException(str, chunkStart, chunkEnd, "Unexpected end of expression");
                        }
                    }
                    string chunk=str.Substring(chunkStart, chunkEnd-chunkStart);

                    //see what we got
                    BoolBinaryOperatorDelegate binOp=FindBinaryOperator(chunk);
                    if (expressionNext) //expression
                    {
                        if (binOp!=null)
                        {
                            throw new InvalidExpressionException(str, chunkStart, chunkEnd, "Unexpected binary operator.");
                        }

                        Expression exp=new Expression();
                        exp.ParseSingleExpression(str, chunkStart, end, out chunkEnd);
                        workingParameters.Add(exp);

                        expressionNext=false;
                    }
                    else //binary operator
                    {
                        if (binOp==null)
                        {
                            throw new InvalidExpressionException(str, chunkStart, chunkEnd, "Expected binary operator or end of expression.");
                        }

                        operations.Add(binOp);

                        expressionNext=true;
                    }
                }

                //convert the temporary lists to arrays
                parameters=workingParameters.ToArray();
                Operations=operations.ToArray();

                if (Operations.Length==0 && Parameters.Length==1) //rather than making a dummy pass through entry, move the one parameter expression to ourself
                {
                    CopyFrom(Parameters[0]);
                }
            }

            private void ParseSingleExpression(string str, int start, int end, out int foundEnd)
            {
                sourceString=str;
                sourceStringStart=start;
                sourceStringEnd=end;

                //grab a chunk
                int chunkStart=start, chunkEnd=start;
                GetNextChunk(str, start, end, out chunkStart, out chunkEnd);

                //check if it's the end
                if (chunkStart==chunkEnd)
                {
                    throw new InvalidExpressionException(str, chunkStart, chunkEnd, "An empty expression is not valid here");
                }
                string chunk=str.Substring(chunkStart, chunkEnd-chunkStart);
                string lowerChunk=chunk.ToLower();

                //check if it's a group
                if (chunk[0]=='(')
                {
                    Expression tempGroup=new Expression();
                    tempGroup.ParseExpressionSequence(str, chunkStart+1, chunkEnd-1);
                    CopyFrom(tempGroup);
                    foundEnd=chunkEnd;
                    return;
                }

                //check if we got a unary operator
                BoolUnaryOperatorDelegate unaryOp=FindBoolUnaryOperator(chunk);
                if (unaryOp!=null)
                {
                    type=ExpressionType.BoolUnaryOperation;

                    Operations=new Delegate[1];
                    Operations[0]=unaryOp;

                    parameters=new Expression[1]{new Expression()};
                    parameters[0].ParseSingleExpression(str, chunkEnd, end, out foundEnd);
                    return;
                }

                //check if this is a bool function name
                if (BoolFunctionDictionary.ContainsKey(lowerChunk))
                {
                    FunctionInformation boolFunc=BoolFunctionDictionary[lowerChunk];
                    type=ExpressionType.BoolFunction;

                    Operations=new Delegate[1];
                    Operations[0]=boolFunc.CallFunction;

                    //parse parameters then validate the parameters work for this function
                    int paramStart, paramEnd;
                    GetNextChunk(str, chunkEnd, end, out paramStart, out paramEnd);
                    if (paramStart==paramEnd || str[paramStart]!='(')
                    {
                        throw new InvalidExpressionException(str, chunkEnd, end, "Expected '('");
                    }

                    parameters=ParseCommaSeparatedExpressions(str, paramStart+1, paramEnd-1);
                    boolFunc.ValidationFunction(Parameters, str, chunkStart, paramEnd);

                    foundEnd=paramEnd;
                    return;
                }

                //check if this is a values function name
                if (ValuesFunctionDictionary.ContainsKey(lowerChunk))
                {
                    FunctionInformation valuesFunc=ValuesFunctionDictionary[lowerChunk];
                    type=ExpressionType.ValuesFunction;

                    Operations=new Delegate[1];
                    Operations[0]=valuesFunc.CallFunction;

                    //parse parameters then validate the parameters work for this function
                    int paramStart, paramEnd;
                    GetNextChunk(str, chunkEnd, end, out paramStart, out paramEnd);
                    if (paramStart==paramEnd || str[paramStart]!='(')
                    {
                        throw new InvalidExpressionException(str, chunkEnd, end, "Expected '('");
                    }

                    parameters=ParseCommaSeparatedExpressions(str, paramStart+1, paramEnd-1);
                    valuesFunc.ValidationFunction(Parameters, str, chunkStart, paramEnd);

                    foundEnd=paramEnd;
                    return;
                }

                //check if this is a value declaration
                if (chunk.ToLower()=="val")
                {
                    int paramStart, paramEnd;
                    GetNextChunk(str, chunkEnd, end, out paramStart, out paramEnd);
                    if (paramStart==paramEnd || str[paramStart]!='(')
                    {
                        throw new InvalidExpressionException(str, chunkEnd, end, "Expected '('");
                    }

                    type=ExpressionType.Values;
                    string []vals=ParseCommaSeparatedStrings(str, paramStart+1, paramEnd-1);
                    if (vals.Length==0)
                    {
                        throw new InvalidExpressionException(str, paramStart+1, paramEnd-1, "value declarator must contain at least one value");
                    }

                    Values=new ValueSet();
                    foreach (string v in vals)
                    {
                        Values.Add(new Value(v));
                    }

                    foundEnd=paramEnd;
                    return;
                }

                //check if it's a tag name declaration
                if (chunk.ToLower()=="tag")
                {
                    int paramStart, paramEnd;
                    GetNextChunk(str, chunkEnd, end, out paramStart, out paramEnd);
                    if (paramStart==paramEnd || str[paramStart]!='(')
                    {
                        throw new InvalidExpressionException(str, chunkEnd, end, "Expected '('");
                    }

                    type=ExpressionType.Tags;
                    Tags=ParseCommaSeparatedStrings(str, paramStart+1, paramEnd-1);
                    if (Tags.Length==0)
                    {
                        throw new InvalidExpressionException(str, paramStart+1, paramEnd-1, "tag declarator must contain at least one name");
                    }

                    foundEnd=paramEnd;
                    return;
                }

                //it didn't match anything known
                throw new InvalidExpressionException(str, chunkStart, chunkEnd, "Unknown function or operator: "+chunk);
            }

            private static Expression[] ParseCommaSeparatedExpressions(string str, int start, int end)
            {
                //find the pieces
                int stringCount;
                int []stringStarts;
                int []stringEnds;
                ParseCommaSeparatedStrings(str, start, end, out stringCount, out stringStarts, out stringEnds);

                //process all the pieces
                List<Expression> expressions=new List<Expression>();

                for (int s=0; s<stringCount; ++s)
                {
                    Expression exp=new Expression();
                    exp.ParseExpressionSequence(str, stringStarts[s], stringEnds[s]);
                    expressions.Add(exp);
                }

                return expressions.ToArray();
            }

            private static string[] ParseCommaSeparatedStrings(string str, int start, int end)
            {
                int stringCount;
                int []stringStarts;
                int []stringEnds;
                ParseCommaSeparatedStrings(str, start, end, out stringCount, out stringStarts, out stringEnds);

                List<string> strings=new List<string>();

                for (int s=0; s<stringCount; ++s)
                {
                    strings.Add(str.Substring(stringStarts[s], stringEnds[s]-stringStarts[s]));
                }

                return strings.ToArray();
            }

            private static void ParseCommaSeparatedStrings(string str, int start, int end, out int outStringCount, out int []outStringStarts, out int []outStringEnds)
            {
                //empty list is ok here
                int chunkStart=start, chunkEnd=start;
                GetNextChunk(str, start, end, out chunkStart, out chunkEnd);
                if (chunkStart==chunkEnd)
                {
                    outStringCount=0;
                    outStringStarts=new int[0];
                    outStringEnds=new int[0];
                    return;
                }

                //process all the pieces
                List<int> stringStarts=new List<int>();
                List<int> stringEnds=new List<int>();

                int pos=start;
                while (pos<end)
                {
                    int paramEnd=FindNextComma(str, pos, end);

                    stringStarts.Add(pos);
                    stringEnds.Add(paramEnd);

                    if (str[paramEnd]==',') //verify that this is not a dangling comma
                    {
                        GetNextChunk(str, paramEnd+1, end, out chunkStart, out chunkEnd);
                        if (chunkStart==chunkEnd)
                        {
                            throw new InvalidExpressionException(str, paramEnd, end, "Expected expression after ','");
                        }
                    }

                    pos=paramEnd+1; //skip the comma
                }

                outStringCount=stringStarts.Count;
                outStringStarts=stringStarts.ToArray();
                outStringEnds=stringEnds.ToArray();
            }

            private static void GetNextChunk(string str, int inputStart, int inputEnd, out int foundStart, out int foundEnd)
            {
                if (inputStart>inputEnd)
                {
                    inputStart=inputEnd;
                }

                foundStart=SkipWhiteSpace(str, inputStart, inputEnd);
                foundEnd=foundStart;
                if (foundStart==inputEnd)
                {
                    return;
                }

                if (str[foundStart]=='(') //sub-expression
                {
                    foundEnd=FindMatchingCloseBracket(str, foundStart, inputEnd);
                }
                else //normal search
                {
                    bool isCharacterString=false;
                    bool isSymbolString=false;

                    for (foundEnd=foundStart; foundEnd<inputEnd; ++foundEnd)
                    {
                        if (IsWhiteSpace(str[foundEnd])) //end of chunk
                        {
                            return;
                        }
                        else if (IsValidAlphaNumeric(str[foundEnd]) || str[foundEnd]=='.') //we allow . so that node names can be used as strings
                        {
                            if (isSymbolString) //we were walking symbols and hit a non-symbol
                            {
                                return;
                            }

                            isCharacterString=true;
                        }
                        else if (IsValidSymbol(str[foundEnd]))
                        {
                            if (isCharacterString) //we were walking characters and hit a non-character
                            {
                                return;
                            }

                            isSymbolString=true;

                            //if we form a known symbol then stop
                            string chunk=str.Substring(foundStart, foundEnd-foundStart);
                            if (FindBinaryOperator(chunk)!=null || FindBoolUnaryOperator(chunk)!=null || str[foundEnd]=='(')
                            {
                                //There are some two digit operators whole first character matches a one digit operator.  Check for that and favor the two digit ones if found.
                                if (foundEnd<inputEnd)
                                {
                                    string chunkPlusOne=str.Substring(foundStart, foundEnd-foundStart+1);
                                    if (FindBinaryOperator(chunkPlusOne)!=null || FindBoolUnaryOperator(chunkPlusOne)!=null)
                                    {
                                        ++foundEnd;
                                    }
                                }

                                return;
                            }
                        }
                        else
                        {
                            throw new InvalidExpressionException(str, foundEnd, foundEnd, "Invalid character '"+str[foundEnd]+"'");
                        }
                    }
                }
            }

            private static int SkipWhiteSpace(string str, int start, int end)
            {
                int pos=start;
                while (pos<end)
                {
                    if (!IsWhiteSpace(str[pos]))
                    {
                        return pos;
                    }
                    ++pos;
                }

                return pos;
            }

            //finds the next comma.  if it encounters a ( it will skip until the matching ) is found.
            private static int FindNextComma(string str, int start, int end)
            {
                int pos=start;
                while (pos<end)
                {
                    if (str[pos]=='(')
                    {
                        pos=FindMatchingCloseBracket(str, pos, end);
                    }
                    else if (str[pos]==',')
                    {
                        return pos;
                    }
                    ++pos;
                }

                if (pos>end)
                {
                    pos=end;
                }

                return pos;
            }

            private static int FindMatchingCloseBracket(string str, int start, int end)
            {
                int depth=1;

                for (int pos=start+1; pos<end; ++pos)
                {
                    if (str[pos]=='(')
                    {
                        ++depth;
                    }
                    else if (str[pos]==')')
                    {
                        --depth;
                        if (depth==0)
                        {
                            return pos+1;
                        }
                    }
                }

                throw new InvalidExpressionException(str, start, end, "No matching ')' found");
            }

            private static bool IsValidSymbol(char c)
            {
                if (c=='&' || c=='|' || c=='^' || c=='(' || c==')' || c==',' || c=='!' || c=='=' || c=='<' || c=='>')
                {
                    return true;
                }

                return false;
            }

            private static bool IsValidAlphaNumeric(char c)
            {
                if ((c>='a' && c<='z') || (c>='A' && c<='Z') || (c>='0' && c<='9') || c=='_')
                {
                    return true;
                }

                return false;
            }

            private static bool IsWhiteSpace(char c)
            {
                if (c==' ' || c=='\t' || c=='\n' || c=='\r')
                {
                    return true;
                }

                return false;
            }

            private static BoolBinaryOperatorDelegate FindBinaryOperator(string chunk)
            {
                if (chunk=="&&")
                {
                    return BoolBinaryEvaluateAnd;
                }
                else if (chunk=="||")
                {
                    return BoolBinaryEvaluateOr;
                }
                else if (chunk=="^^")
                {
                    return BoolBinaryEvaluateXor;
                }
                else if (chunk=="==")
                {
                    return BoolBinaryEvaluateEqual;
                }
                else if (chunk=="!=")
                {
                    return BoolBinaryEvaluateNotEqual;
                }
                else if (chunk=="<")
                {
                    return BoolBinaryEvaluateLess;
                }
                else if (chunk=="<=")
                {
                    return BoolBinaryEvaluateLessEqual;
                }
                else if (chunk==">")
                {
                    return BoolBinaryEvaluateGreater;
                }
                else if (chunk==">=")
                {
                    return BoolBinaryEvaluateGreaterEqual;
                }

                return null;
            }

            private static BoolUnaryOperatorDelegate FindBoolUnaryOperator(string chunk)
            {
                if (chunk=="!")
                {
                    return BoolUnaryEvaluateNot;
                }

                return null;
            }

            //binary operator evaluators
            private static bool BoolBinaryEvaluateAnd(TestNode node, Expression e1, Expression e2)
            {
                return e1.EvaluateBool(node) && e2.EvaluateBool(node);
            }

            private static bool BoolBinaryEvaluateOr(TestNode node, Expression e1, Expression e2)
            {
                return e1.EvaluateBool(node) || e2.EvaluateBool(node);
            }

            private static bool BoolBinaryEvaluateXor(TestNode node, Expression e1, Expression e2)
            {
                return e1.EvaluateBool(node) ^ e2.EvaluateBool(node);
            }

            private static bool BoolBinaryEvaluateEqual(TestNode node, Expression e1, Expression e2)
            {
                ValueSet leftValues=e1.EvaluateValues(node);
                ValueSet rightValues=e2.EvaluateValues(node);

                if (leftValues.Count!=rightValues.Count)
                {
                    return false;
                }

                foreach (Value lv in leftValues)
                {
                    if (!rightValues.ContainsValue(lv))
                    {
                        return false;
                    }
                }

                return true;
            }

            private static bool BoolBinaryEvaluateNotEqual(TestNode node, Expression e1, Expression e2)
            {
                return !BoolBinaryEvaluateEqual(node, e1, e2);
            }

            private static bool BoolBinaryEvaluateLess(TestNode node, Expression e1, Expression e2)
            {
                ValueSet leftValues=e1.EvaluateValues(node);
                ValueSet rightValues=e2.EvaluateValues(node);

                if (leftValues.Count==0 || rightValues.Count==0)
                {
                    return false;
                }

                foreach (Value lv in leftValues)
                {
                    foreach (Value rv in rightValues)
                    {
                        if (!(lv.ToInteger()<rv.ToInteger()))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            private static bool BoolBinaryEvaluateLessEqual(TestNode node, Expression e1, Expression e2)
            {
                ValueSet leftValues=e1.EvaluateValues(node);
                ValueSet rightValues=e2.EvaluateValues(node);

                if (leftValues.Count==0 || rightValues.Count==0)
                {
                    return false;
                }

                foreach (Value lv in leftValues)
                {
                    foreach (Value rv in rightValues)
                    {
                        if (!(lv.ToInteger()<=rv.ToInteger()))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            private static bool BoolBinaryEvaluateGreater(TestNode node, Expression e1, Expression e2)
            {
                ValueSet leftValues=e1.EvaluateValues(node);
                ValueSet rightValues=e2.EvaluateValues(node);

                if (leftValues.Count==0 || rightValues.Count==0)
                {
                    return false;
                }

                foreach (Value lv in leftValues)
                {
                    foreach (Value rv in rightValues)
                    {
                        if (!(lv.ToInteger()>rv.ToInteger()))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            private static bool BoolBinaryEvaluateGreaterEqual(TestNode node, Expression e1, Expression e2)
            {
                ValueSet leftValues=e1.EvaluateValues(node);
                ValueSet rightValues=e2.EvaluateValues(node);

                if (leftValues.Count==0 || rightValues.Count==0)
                {
                    return false;
                }

                foreach (Value lv in leftValues)
                {
                    foreach (Value rv in rightValues)
                    {
                        if (!(lv.ToInteger()>=rv.ToInteger()))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            //unary operator evaluators
            private static bool BoolUnaryEvaluateNot(TestNode node, Expression exp)
            {
                return !exp.EvaluateBool(node);
            }

            //delegates for operators
            private delegate bool BoolBinaryOperatorDelegate(TestNode node, Expression left, Expression right);
            private delegate bool BoolUnaryOperatorDelegate(TestNode node, Expression left);

            //function information and delegates
            public delegate bool BoolFunctionDelegate(TestNode node, Expression []parameters);
            public delegate string[] TagsFunctionDelegate(TestNode node, Expression []parameters);
            public delegate ValueSet ValuesFunctionDelegate(TestNode node, Expression []parameters);

            public delegate void ValidateFunctionParametersDelegate(Expression []parameters, string expStr, int expStart, int expEnd); //the last 3 parameters to all of these are purely so that a correct InvalidExpressionException can be thrown.

            public class FunctionInformation
            {
                public ValidateFunctionParametersDelegate ValidationFunction;
                public Delegate CallFunction;

                public string HelpText;

                public FunctionInformation(ValidateFunctionParametersDelegate validation, Delegate call, string helpText)
                {
                    ValidationFunction=validation;
                    CallFunction=call;
                    HelpText=helpText;
                }
            };

            public static void RegisterCustomBoolFunction(string name, FunctionInformation fi)
            {
                string lowerName=name.ToLower();
                if (!BoolFunctionDictionary.ContainsKey(lowerName))
                {
                    BoolFunctionDictionary.Add(lowerName, fi);
                }
                else
                {
                    BoolFunctionDictionary[lowerName]=fi;
                }
            }

            public static void RegisterCustomValuesFunction(string name, FunctionInformation fi)
            {
                string lowerName=name.ToLower();
                if (!ValuesFunctionDictionary.ContainsKey(lowerName))
                {
                    ValuesFunctionDictionary.Add(lowerName, fi);
                }
                else
                {
                    ValuesFunctionDictionary[lowerName]=fi;
                }
            }

            //backing and setup for built-in functions
            private static Dictionary<string, FunctionInformation> BoolFunctionDictionary=new Dictionary<string, FunctionInformation>();
            private static Dictionary<string, FunctionInformation> ValuesFunctionDictionary=new Dictionary<string, FunctionInformation>();

            static Expression()
            {
                //bool functions
                RegisterCustomBoolFunction("nodehastag", new FunctionInformation(SingleTagParameter_Validate, new BoolFunctionDelegate(NodeHasTag_Call), "NodeHasTag(tag)   Returns true if the node has a specific tag on it."));
                RegisterCustomBoolFunction("trunkhastag", new FunctionInformation(SingleTagParameter_Validate, new BoolFunctionDelegate(TrunkHasTag_Call), "TrunkHasTag(tag)   Returns true if the node or any parent node has a specific tag on it."));
                RegisterCustomBoolFunction("branchhastag", new FunctionInformation(SingleTagParameter_Validate, new BoolFunctionDelegate(BranchHasTag_Call), "BranchHasTag(tag)   Returns true if the node or any child nodes have a specific tag on it."));
                RegisterCustomBoolFunction("treehastag", new FunctionInformation(SingleTagParameter_Validate, new BoolFunctionDelegate(TreeHasTag_Call), "TreeHasTag(tag)   Returns true if the node, any parent nodes, or any child nodes have a specific tag on it."));
                RegisterCustomBoolFunction("isleafnode", new FunctionInformation(NoParameter_Validate, new BoolFunctionDelegate(IsLeafNode_Call), "IsLeafNode()   Returns true if the node is a leaf in the tree."));

                //values functions
                RegisterCustomValuesFunction("nodevalues", new FunctionInformation(TagsParameter_Validate, new ValuesFunctionDelegate(NodeValues_Call), "NodeValues(tags)   Returns the values for a tag on a node."));
                RegisterCustomValuesFunction("nearesttrunkvalues", new FunctionInformation(TagsParameter_Validate, new ValuesFunctionDelegate(NearestTrunkValues_Call), "NearestTrunkValues(tags)   Searches the node and up the tree from the node and returns the values for the first instance of a tag that is found."));
                RegisterCustomValuesFunction("trunkvalues", new FunctionInformation(TagsParameter_Validate, new ValuesFunctionDelegate(TrunkValues_Call), "TrunkValues(tags)   Returns the values for a tag from a node and all parent nodes."));
                RegisterCustomValuesFunction("branchvalues", new FunctionInformation(TagsParameter_Validate, new ValuesFunctionDelegate(BranchValues_Call), "TrunkValues(tags)   Returns the values for a tag from a node and all child nodes."));
                RegisterCustomValuesFunction("treevalues", new FunctionInformation(TagsParameter_Validate, new ValuesFunctionDelegate(TreeValues_Call), "TrunkValues(tags)   Returns the values for a tag from a node, all parent nodes, and all child nodes."));
                RegisterCustomValuesFunction("nodename", new FunctionInformation(NoParameter_Validate, new ValuesFunctionDelegate(NodeName_Call), "NodeName()   Returns the individual name of the node."));
                RegisterCustomValuesFunction("nodefullname", new FunctionInformation(NoParameter_Validate, new ValuesFunctionDelegate(NodeFullName_Call), "NodeFullName()   Returns the fully-qualified name of the node within the tree."));
            }

            //validation of functions
            public static void SingleTagParameter_Validate(Expression []parameters, string expStr, int expStart, int expEnd)
            {
                if (parameters.Length!=1)
                {
                    throw new InvalidExpressionException(expStr, expStart, expEnd, "Function requires exactly 1 parameter.");
                }

                if (!(parameters[0].Type==ExpressionType.Tags || parameters[0].Type==ExpressionType.TagsFunction))
                {
                    throw new InvalidExpressionException(expStr, expStart, expEnd, "Function parameter 0 must be a tag.");
                }

                if (parameters[0].Type==ExpressionType.Tags && parameters[0].Tags.Length!=1)
                {
                    throw new InvalidExpressionException(expStr, expStart, expEnd, "Function requires exactly 1 tag as a parameter.");
                }
            }

            public static void TagsParameter_Validate(Expression []parameters, string expStr, int expStart, int expEnd)
            {
                if (parameters.Length!=1)
                {
                    throw new InvalidExpressionException(expStr, expStart, expEnd, "Function requires exactly 1 parameter.");
                }

                if (!(parameters[0].Type==ExpressionType.Tags || parameters[0].Type==ExpressionType.TagsFunction))
                {
                    throw new InvalidExpressionException(expStr, expStart, expEnd, "Function parameter 0 must be a tag.");
                }
            }

            public static void NoParameter_Validate(Expression []parameters, string expStr, int expStart, int expEnd)
            {
                if (parameters.Length!=0)
                {
                    throw new InvalidExpressionException(expStr, expStart, expEnd, "Function requires exactly 0 parameters.");
                }
            }

            //implementation of bool functions
            public static bool NodeHasTag_Call(TestNode node, Expression []parameters)
            {
                string []tagToFind=parameters[0].EvaluateTags(node);
                if (tagToFind.Length!=1)
                {
                    throw new ExpressionEvaluationException(parameters[0].SourceString, parameters[0].SourceStringStart, parameters[0].SourceStringEnd, "NodeHasTag requires exactly 1 tag as a parameter.");
                }

                return node.TaggingData.GetNodeTags().ContainsKey(tagToFind[0]);
            }

            public static bool TrunkHasTag_Call(TestNode node, Expression []parameters)
            {
                string []tagToFind=parameters[0].EvaluateTags(node);
                if (tagToFind.Length!=1)
                {
                    throw new ExpressionEvaluationException(parameters[0].SourceString, parameters[0].SourceStringStart, parameters[0].SourceStringEnd, "NodeHasTag requires exactly 1 tag as a parameter.");
                }

                return node.TaggingData.GetAllTrunkTags().ContainsKey(tagToFind[0]);
            }

            public static bool BranchHasTag_Call(TestNode node, Expression []parameters)
            {
                string []tagToFind=parameters[0].EvaluateTags(node);
                if (tagToFind.Length!=1)
                {
                    throw new ExpressionEvaluationException(parameters[0].SourceString, parameters[0].SourceStringStart, parameters[0].SourceStringEnd, "NodeHasTag requires exactly 1 tag as a parameter.");
                }

                return node.TaggingData.GetAllBranchTags().ContainsKey(tagToFind[0]);
            }

            public static bool TreeHasTag_Call(TestNode node, Expression []parameters)
            {
                string []tagToFind=parameters[0].EvaluateTags(node);
                if (tagToFind.Length!=1)
                {
                    throw new ExpressionEvaluationException(parameters[0].SourceString, parameters[0].SourceStringStart, parameters[0].SourceStringEnd, "NodeHasTag requires exactly 1 tag as a parameter.");
                }

                return node.TaggingData.GetAllTreeTags().ContainsKey(tagToFind[0]);
            }

            public static bool IsLeafNode_Call(TestNode node, Expression []parameters)
            {
                return (node.ChildrenCount==0);
            }

            //implementation of values functions
            public static ValueSet NodeValues_Call(TestNode node, Expression []parameters)
            {
                string []tagsToFind=parameters[0].EvaluateTags(node);

                ValueSet values=new ValueSet();
                foreach (string tag in tagsToFind)
                {
                    ValueSet curValues=node.TaggingData.GetNodeValues(tag);
                    values.MergeFrom(curValues);
                }

                return values;
            }

            public static ValueSet NearestTrunkValues_Call(TestNode node, Expression []parameters)
            {
                string []tagsToFind=parameters[0].EvaluateTags(node);

                ValueSet values=new ValueSet();
                foreach (string tag in tagsToFind)
                {
                    ValueSet curValues=node.TaggingData.GetNearestTrunkValues(tag);
                    values.MergeFrom(curValues);
                }

                return values;
            }

            public static ValueSet TrunkValues_Call(TestNode node, Expression []parameters)
            {
                string []tagsToFind=parameters[0].EvaluateTags(node);

                ValueSet values=new ValueSet();
                foreach (string tag in tagsToFind)
                {
                    ValueSet curValues=node.TaggingData.GetAllTrunkValues(tag);
                    values.MergeFrom(curValues);
                }

                return values;
            }

            public static ValueSet BranchValues_Call(TestNode node, Expression []parameters)
            {
                string []tagsToFind=parameters[0].EvaluateTags(node);

                ValueSet values=new ValueSet();
                foreach (string tag in tagsToFind)
                {
                    ValueSet curValues=node.TaggingData.GetAllBranchValues(tag);
                    values.MergeFrom(curValues);
                }

                return values;
            }

            public static ValueSet TreeValues_Call(TestNode node, Expression []parameters)
            {
                string []tagsToFind=parameters[0].EvaluateTags(node);

                ValueSet values=new ValueSet();
                foreach (string tag in tagsToFind)
                {
                    ValueSet curValues=node.TaggingData.GetAllTreeValues(tag);
                    values.MergeFrom(curValues);
                }

                return values;
            }

            public static ValueSet NodeName_Call(TestNode node, Expression []parameters)
            {
                ValueSet values=new ValueSet();
                values.Add(new Value(node.Name));
                return values;
            }

            public static ValueSet NodeFullName_Call(TestNode node, Expression []parameters)
            {
                ValueSet values=new ValueSet();
                values.Add(new Value(node.FullName));
                return values;
            }

            //functions to evaluate an expression as a specific type
            public ValueSet EvaluateValues(TestNode node)
            {
                if (Type==ExpressionType.Tags)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Cannot evaluate tags as values");
                }
                else if (Type==ExpressionType.Values)
                {
                    return Values;
                }
                else if (Type==ExpressionType.BoolBinaryOperations)
                {
                    BoolBinaryOperatorDelegate callDelegate=(BoolBinaryOperatorDelegate)Operations[0];
                    bool lastResult=callDelegate(node, Parameters[0], Parameters[1]);

                    for (int ops=1; ops<Operations.Length; ++ops)
                    {
                        //wrap the last result in an expression so we call use it is a parameter
                        Expression lastResultExp=new Expression();
                        lastResultExp.type=ExpressionType.Values;
                        lastResultExp.Values=new ValueSet();
                        lastResultExp.Values.Add(new Value(lastResult));

                        //call it
                        callDelegate=(BoolBinaryOperatorDelegate)Operations[ops];
                        lastResult=callDelegate(node, lastResultExp, Parameters[ops+1]);
                    }

                    ValueSet values=new ValueSet();
                    values.Add(new Value(lastResult));
                    return values;
                }
                else if (Type==ExpressionType.BoolUnaryOperation)
                {
                    BoolUnaryOperatorDelegate callDelegate=(BoolUnaryOperatorDelegate)Operations[0];
                    bool value=callDelegate(node, Parameters[0]);

                    ValueSet values=new ValueSet();
                    values.Add(new Value(value));
                    return values;
                }
                else if (Type==ExpressionType.TagsFunction)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Cannot evaluate tags as values");
                }
                else if (Type==ExpressionType.ValuesFunction)
                {
                    ValuesFunctionDelegate callDelegate=(ValuesFunctionDelegate)Operations[0];
                    ValueSet values=callDelegate(node, Parameters);

                    return values;
                }
                else if (Type==ExpressionType.BoolFunction)
                {
                    BoolFunctionDelegate callDelegate=(BoolFunctionDelegate)Operations[0];
                    bool value=callDelegate(node, Parameters);

                    ValueSet values=new ValueSet();
                    values.Add(new Value(value));
                    return values;
                }
                else
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Unhandled expression type: "+Type);
                }
            }

            public bool EvaluateBool(TestNode node)
            {
                ValueSet values=EvaluateValues(node);
                if (values.Count!=1)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Must have exactly 1 value to evaluate as a bool");
                }

                return values[0].ToBool();
            }

            public long EvaluateInteger(TestNode node)
            {
                ValueSet values=EvaluateValues(node);
                if (values.Count!=1)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Must have exactly 1 value to evaluate as an integer");
                }

                return values[0].ToInteger();
            }

            public string EvaluateString(TestNode node)
            {
                ValueSet values=EvaluateValues(node);
                if (values.Count!=1)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Must have exactly 1 value to evaluate as a string");
                }

                return values[0].ToString();
            }

            public string[] EvaluateTags(TestNode node)
            {
                if (Type==ExpressionType.Tags)
                {
                    return Tags;
                }
                else if (Type==ExpressionType.Values)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Cannot evaluate a value as tag");
                }
                else if (Type==ExpressionType.BoolBinaryOperations)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Cannot evaluate a boolean binary operation as a tag");
                }
                else if (Type==ExpressionType.BoolUnaryOperation)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Cannot evaluate a unary function as a tag");
                }
                else if (Type==ExpressionType.TagsFunction)
                {
                    TagsFunctionDelegate callDelegate=(TagsFunctionDelegate)Operations[0];
                    return callDelegate(node, Parameters);
                }
                else if (Type==ExpressionType.ValuesFunction)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Cannot evaluate a values function as a tag");
                }
                else if (Type==ExpressionType.BoolFunction)
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Cannot evaluate a boolean as a tag");
                }
                else
                {
                    throw new ExpressionEvaluationException(sourceString, sourceStringStart, sourceStringEnd, "Unhandled expression type: "+Type);
                }
            }

            //Retrieves a help string describing how to use expressions
            public static string GetHelpText()
            {
                string help="";
                help+="Expressions allow you specify a filter for an operation that will be applied to a set of TestNodes.  The final result of an expression is a boolean.  If it evaluates to true for a TestNode, the specified operation will be applied to that TestNode.\n\n";

                help+="Expressions are comprised of literal declarations, binary operations, unary operations, grouping, and functions.  There are two types that an expression or part of an expression can evaluate to: Tags or Values.  Values themself are stored as a string, but can be interpreted as a boolean or integer in some contexts.\n\n";

                help+="--Literal Declarations--\n";
                help+="    Tag(Name, [Name2], [...])   Declares one or more tags.\n";
                help+="    Val(Value, [Value2], [...])   Declares one or more values.\n\n";

                help+="--Binary operations--\n";
                help+="All Binary operations return a value type, representing a boolean result.\n";
                help+="IMPORTANT: Binary operations are evaluated left to right with NO operator precedence.  Use grouping when neccesary.\n";
                help+="    exp == exp   Returns true if both expressions contain all the same values.\n";
                help+="    exp != exp   Returns true if either expression contains different values.\n";
                help+="    exp < exp   Both expressions are evaluated as integers.  Returns true if all values in the left set are less than all values in the right set.\n";
                help+="    exp > exp   Both expressions are evaluated as integers.  Returns true if all values in the left set are greater than all values in the right set.\n";
                help+="    exp <= exp   Both expressions are evaluated as integers.  Returns true if all values in the left set are less than or equal to all values in the right set.\n";
                help+="    exp >= exp   Both expressions are evaluated as integers.  Returns true if all values in the left set are greater than or equal to all values in the right set.\n";
                help+="    exp && exp   Both expressions are evaluated as boolean, and must be a single value.  Returns true if both sides are true.\n";
                help+="    exp || exp   Both expressions are evaluated as boolean, and must be a single value.  Returns true if either side is true.\n";
                help+="    exp ^^ exp   Both expressions are evaluated as boolean, and must be a single value.  Returns true if exactly one side is true.\n\n";

                help+="--Unary operations--\n";
                help+="All Unary operations return a value type, representing a boolean result.\n";
                help+="    !exp   Expression is evaluated as a boolean and must be a single value.  Returns true if the expression is false.\n\n";

                help+="--Grouping operations--\n";
                help+="    ()   Parethesis can be placed around parts of expressions to specific grouping or order of operations.\n\n";

                help+="--Boolean functions--\n";
                help+="All of these return a single value that represents a boolean.\n";
                foreach (KeyValuePair<string,FunctionInformation> fi in BoolFunctionDictionary)
                {
                    help+="    "+fi.Value.HelpText+"\n";
                }
                help+="\n";

                help+="--Value functions--\n";
                help+="These can return any number of values.\n";
                foreach (KeyValuePair<string,FunctionInformation> fi in ValuesFunctionDictionary)
                {
                    help+="    "+fi.Value.HelpText+"\n";
                }
                help+="\n";

                return help;
            }
        }; //class Expression
#endregion Expressions
    }; //class NodeTaggingData
}
