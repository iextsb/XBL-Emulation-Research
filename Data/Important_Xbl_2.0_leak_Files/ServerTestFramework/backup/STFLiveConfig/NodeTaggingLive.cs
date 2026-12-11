using System;
using System.Collections.Generic;
using ServerTestFramework.Utilities;

namespace ServerTestFramework
{
    public class NodeTaggingLive
    {
        private static Dictionary<string, int> FrequencyValues=new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);

        public static void RegisterLiveExpressions()
        {
            //bool functions
            NodeTaggingData.Expression.RegisterCustomBoolFunction(EnvRequirementAttribute.TagName, new NodeTaggingData.Expression.FunctionInformation(OneParamMultiValues_Validate, new NodeTaggingData.Expression.BoolFunctionDelegate(EnvRequirement_Call), EnvRequirementAttribute.TagName+"(values)   Returns true if the node or any parent node's EnvironmentRequirement values are less than the values specified."));
            NodeTaggingData.Expression.RegisterCustomBoolFunction(OwnerAttribute.TagName, new NodeTaggingData.Expression.FunctionInformation(OneParamMultiValues_Validate, new NodeTaggingData.Expression.BoolFunctionDelegate(Owner_Call), OwnerAttribute.TagName+"(values)   Returns true if the nearest node up the tree's Owner value matches any of the values specified."));
            NodeTaggingData.Expression.RegisterCustomBoolFunction(TestFrequencyAttribute.TagName, new NodeTaggingData.Expression.FunctionInformation(OneParamDirectValue_Validate, new NodeTaggingData.Expression.BoolFunctionDelegate(TestFrequency_Call), TestFrequencyAttribute.TagName+"(values)   Returns true if the nearest node up the tree's TestFrequency value is a subset of the specified value.  Valid values are: BVT < Daily < Regression"));

            //frequency values
            FrequencyValues.Add("BVT", 1);
            FrequencyValues.Add("Daily", 2);
            FrequencyValues.Add("Weekly", 2); //old value still accepted for compatability, needs removed eventually
            FrequencyValues.Add("Regression", 3);
            FrequencyValues.Add("Full", 3); //old value still accepted for compatability, needs removed eventually
        }

        //validation of functions
        public static void OneParamMultiValues_Validate(NodeTaggingData.Expression []parameters, string expStr, int expStart, int expEnd)
        {
            if (parameters.Length!=1)
            {
                throw new NodeTaggingData.InvalidExpressionException(expStr, expStart, expEnd, "Function requires exactly 1 parameter.");
            }

            if (!(parameters[0].Type==NodeTaggingData.ExpressionType.Values || parameters[0].Type==NodeTaggingData.ExpressionType.ValuesFunction))
            {
                throw new NodeTaggingData.InvalidExpressionException(expStr, expStart, expEnd, "Function parameter 0 must be a value.");
            }
        }

        //validation of functions
        public static void OneParamDirectValue_Validate(NodeTaggingData.Expression []parameters, string expStr, int expStart, int expEnd)
        {
            if (parameters.Length!=1)
            {
                throw new NodeTaggingData.InvalidExpressionException(expStr, expStart, expEnd, "Function requires exactly 1 parameter.");
            }

            if (!(parameters[0].Type==NodeTaggingData.ExpressionType.Values))
            {
                throw new NodeTaggingData.InvalidExpressionException(expStr, expStart, expEnd, "Function parameter 0 must be a direct value.");
            }
        }

        //implementation of bool functions
        public static bool EnvRequirement_Call(TestNode node, NodeTaggingData.Expression []parameters)
        {
            if (node.ChildrenCount!=0) //only evaluate leaf nodes
            {
                return false;
            }

            //first we consolidate all requirements start from this node and walking up the tree
            Dictionary<string, NodeTaggingData.ValueSet> allBranchTags=node.TaggingData.GetAllTrunkTags();
            if (!allBranchTags.ContainsKey(EnvRequirementAttribute.TagName)) //no requirements so allow it
            {
                return true;
            }

            NodeTaggingData.ValueSet requirements=allBranchTags[EnvRequirementAttribute.TagName];

            //now compare that to the list of values specified that this environment has
            NodeTaggingData.ValueSet availables=parameters[0].EvaluateValues(node);

            foreach (NodeTaggingData.Value req in requirements)
            {
                if (!availables.ContainsValue(req)) //there is a requirement that is not available
                {
                    return false;
                }
            }

            return true;
        }

        public static bool Owner_Call(TestNode node, NodeTaggingData.Expression []parameters)
        {
            if (node.ChildrenCount!=0) //only evaluate leaf nodes
            {
                return false;
            }

            NodeTaggingData.ValueSet actualOwners=node.TaggingData.GetNearestTrunkValues(OwnerAttribute.TagName);
            NodeTaggingData.ValueSet desiredOwners=parameters[0].EvaluateValues(node);

            foreach (NodeTaggingData.Value des in desiredOwners)
            {
                if (actualOwners.ContainsValue(des))
                {
                    return true;
                }
            }

            return false;
        }

        public static bool TestFrequency_Call(TestNode node, NodeTaggingData.Expression []parameters)
        {
            if (node.ChildrenCount!=0) //only evaluate leaf nodes
            {
                return false;
            }

            string specifiedString=parameters[0].EvaluateString(null);
            if (!FrequencyValues.ContainsKey(specifiedString))
            {
                throw new NodeTaggingData.ExpressionEvaluationException(parameters[0].SourceString, parameters[0].SourceStringStart, parameters[0].SourceStringEnd, "Value passed to Frequency was not a valid frequency value: "+specifiedString);
            }
            int specifiedValue=FrequencyValues[specifiedString];

            int nodeValue=int.MaxValue;
            foreach (NodeTaggingData.Value val in GetFrequencyValues(node))
            {
                if (FrequencyValues.ContainsKey(val.ToString()))
                {
                    int cur=FrequencyValues[val.ToString()];
                    if (cur<nodeValue)
                    {
                        nodeValue=cur;
                    }
                }
                else //if it's an invalid value, set to a value that will never be run
                {
                    nodeValue=int.MaxValue-1; //we use -1 because MaxValue indicates that there was no match
                }
            }

            if (nodeValue==int.MaxValue) //if no matches were found, treat it as if it were tagged with regression
            {
                nodeValue=FrequencyValues["Regression"];
            }

            return nodeValue<=specifiedValue;
        }

        // -- TEMPORARY HELPERS: Functions below here are for convencience of using existing attributes until all parts of the system are switched over to understand generic tagging better.  These WILL be deleted at some point.

        //tags that are not part of the existing standard tags
        public static Dictionary<string, NodeTaggingData.ValueSet> GetGenericNodeTags(TestNode node)
        {
            Dictionary<string, NodeTaggingData.ValueSet> allTags=node.TaggingData.GetNearestTrunkTags();
            Dictionary<string, NodeTaggingData.ValueSet> genericTags=new Dictionary<string, NodeTaggingData.ValueSet>(StringComparer.InvariantCultureIgnoreCase);

            foreach (string key in allTags.Keys)
            {
                string lowerKey=key.ToLower();
                if (lowerKey!=OwnerAttribute.TagName.ToLower() && lowerKey!=TestFrequencyAttribute.TagName.ToLower() && lowerKey!=TestCasePriorityAttribute.TagName.ToLower() && lowerKey!=EnvRequirementAttribute.TagName.ToLower() && lowerKey!=FeatureAreaAttribute.TagName.ToLower())
                {
                    genericTags.Add(key, new NodeTaggingData.ValueSet());

                    foreach (NodeTaggingData.Value v in allTags[key])
                    {
                        genericTags[key].Add(v);
                    }
                }
            }

            return genericTags;
        }

        public static NodeTaggingData.ValueSet GetOwnerValues(TestNode node)
        {
            return node.TaggingData.GetNearestTrunkValues(OwnerAttribute.TagName);
        }

        public static NodeTaggingData.ValueSet GetFrequencyValues(TestNode node)
        {
            return node.TaggingData.GetNearestTrunkValues(TestFrequencyAttribute.TagName);
        }

        public static NodeTaggingData.ValueSet GetPriorityValues(TestNode node)
        {
            return node.TaggingData.GetNearestTrunkValues(TestCasePriorityAttribute.TagName);
        }

        public static NodeTaggingData.ValueSet GetRequirementValues(TestNode node)
        {
            return node.TaggingData.GetAllTrunkValues(EnvRequirementAttribute.TagName);
        }

        public static NodeTaggingData.ValueSet GetFeatureAreaValues(TestNode node)
        {
            return node.TaggingData.GetNearestTrunkValues(FeatureAreaAttribute.TagName);
        }

    }; //class NodeTaggingLive
}
