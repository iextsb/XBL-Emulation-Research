using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Xml;
using ServerTestFramework.Utilities;
using ServerTestFramework.Core.Utilities;

namespace ServerTestFramework
{
    /// <summary>
    /// Type of execution being run.
    /// These should be changed to proper case at some point.
    /// </summary>
    public enum RUN_TYPE
    {
        FUNCTIONAL,
        STRESS,

        RUN_TYPE_COUNT
    };

    #region TestNode - The basic unit of life, the universe, everything
    /// <summary>
    /// The fundamental unit that makes up test groups and test cases.
    /// A node can be either be executed or can contain any number of other nodes as children.
    /// </summary>
    public class TestNode: IDisposable
    {
        #region Data

        //common properties of all nodes
        public string Name               //the local name of this node
        {
            get { return name; }
            set
            {
                if (value==null || value.Length==0)
                {
                    throw new System.Exception("A TestNode's Name may not be null or empty.");
                }

                name=value.Replace('.',' ');
            }
        }
        private string name;
        private string desc      = "";    //a description of the node
        public object []MyValues = null;  //these are the values assigned to each instance of a test node that has multiple instances

        private Dictionary<string,object> ContextData = null; //data shared between tests is stored here.  at the least the root will always have one.

        //A node can be used for either functional or stress or both.
        //We store properties specific to each of those here.  It will be null if it's not of that type.
        public FunctionalNodeData FunctionalData = null;
        public StressNodeData     StressData     = null;

        //generic tagging information, used for filtering or external reporting
        public NodeTaggingData TaggingData = null;

        /// <summary>
        /// The parent node of this node in the tree.
        /// </summary>
        public TestNode Parent
        {
            get { return parent; }
        }

        /// <summary>
        /// The children nodes of this node in the tree.
        /// </summary>
        public IEnumerable<TestNode> Children
        {
            get { return children; }
        }

        public int ChildrenCount
        {
            get { return children.Count; }
        }

        private TestNode             parent;
        private LinkedList<TestNode> children = new LinkedList<TestNode>();

        //these are used to prevent extra pre/post runs from occuring (such as if both stress and functionals are running)
        private bool isOneTimeSetupPerformed = false; //for parameterless call
        private bool []oneTimeSetupTypePerformed = new bool[(int)RUN_TYPE.RUN_TYPE_COUNT];
        private int preRunCount = 0;

        public delegate void TestSetupDelegate();
        private LinkedList<TestSetupDelegate> TestSetupMethods=new LinkedList<TestSetupDelegate>();

        public delegate void TestTearDownDelegate();
        private LinkedList<TestTearDownDelegate> TestTearDownMethods=new LinkedList<TestTearDownDelegate>();

        //for if the node is intended to represent a different (for example a wrapper class that doesn't derive from TestNode)
        private Type representedType=null;
        private object representedObject=null;
        private bool isDummyContainer=false;

        /// <summary>
        /// Description of the test case
        /// </summary>
        public string Desc
        {
            get
            {
                return desc;
            }

            set
            {
                desc = value;
                if (desc==null)
                {
                    desc="";
                }
            }
        }

        /// <summary>
        /// The fully qualified name of the node, which uniquely identifies it in the tree.
        /// </summary>
        public string FullName
        {
            get
            {
                if (Parent == null)
                    return Name;
                else
                    return Parent.FullName + "." + Name;
            }
        }

        /// <summary>
        /// Stores the dll that this node belongs to.
        /// </summary>
        public string ContainingDll
        {
            get
            {
                if (containingDll==null && Parent!=null)
                {
                    return Parent.ContainingDll;
                }
                else
                {
                    return containingDll;
                }
            }
        }
        private string containingDll=null;

        /// <summary>
        /// Returns whether an attribute is present on this node.
        /// </summary>
        public virtual bool HasAttribute(Type t)
        {
            return GetActualType().GetCustomAttributes(t, true).Length > 0;
        }

        /// <summary>
        /// Returns a list of all attributes on this node.
        /// </summary>
        public object[] GetAttributes(Type t)
        {
            return GetAttributes(t, true);
        }

        /// <summary>
        /// Returns a list of all attributes on this node.
        /// </summary>
        public virtual object[] GetAttributes(Type t, bool inherited)
        {
            return GetActualType().GetCustomAttributes(t, inherited);
        }

        public TAttributeType[] GetAttributes<TAttributeType>()
            where TAttributeType : Attribute
        {
            Object[] attrs = GetActualType().GetCustomAttributes(typeof(TAttributeType), true);
            TAttributeType[] typedAttrs = new TAttributeType[attrs.Length];
            for (int i = 0; i < attrs.Length; i++)
            {
                typedAttrs[i] = attrs[i] as TAttributeType;
            }

            return typedAttrs;
        }

        /// <summary>
        /// Returns a single attribute of the requested type
        /// </summary>
        /// <typeparam name="TAttributeType">The type of attribute to get</typeparam>
        /// <returns>An attribute of the given type if it exists, or null otherwise</returns>
        public TAttributeType GetAttribute<TAttributeType>()
            where TAttributeType : Attribute
        {
            Object[] attributes = GetAttributes(typeof(TAttributeType));
            TAttributeType attribute = ((attributes.Length > 0) ? attributes[0] : null) as TAttributeType;

            return attribute;
        }

        //Load our initial attributes that are not type-specific
        protected virtual void LoadAttributes()
        {
            object[] attr=GetAttributes(typeof(DescriptionAttribute));
            if (attr.Length>0)
            {
                DescriptionAttribute da=(DescriptionAttribute)attr[0];
                Desc=da.Desc;
            }

            //search for the setup and teardown attributes on our members
            foreach (MethodInfo mi in GetActualType().GetMethods(BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance))
            {
                bool isSetup=mi.GetCustomAttributes(typeof(TestGroupSetupAttribute), true).Length > 0;
                bool isTeardown=mi.GetCustomAttributes(typeof(TestGroupTearDownAttribute), true).Length > 0;

                if (isSetup)
                {
                    if (mi.IsStatic)
                    {
                        TestSetupMethods.AddLast((TestSetupDelegate)Delegate.CreateDelegate(typeof(TestSetupDelegate), mi));
                    }
                    else
                    {
                        TestSetupMethods.AddLast((TestSetupDelegate)Delegate.CreateDelegate(typeof(TestSetupDelegate), GetActualInstance(), mi));
                    }
                }

                if (isTeardown)
                {
                    if (mi.IsStatic)
                    {
                        TestTearDownMethods.AddLast((TestTearDownDelegate)Delegate.CreateDelegate(typeof(TestTearDownDelegate), mi));
                    }
                    else
                    {
                        TestTearDownMethods.AddLast((TestTearDownDelegate)Delegate.CreateDelegate(typeof(TestTearDownDelegate), GetActualInstance(), mi));
                    }
                }
            }

            //load tags
            TaggingData=new NodeTaggingData(this);
        }

        /// <summary>
        /// Returns the type of the class represented by the TestNode (which may be a wrapper around the real class)
        /// </summary>
        public Type GetActualType()
        {
            return (representedType==null?GetType():representedType);
        }

        /// <summary>
        /// /// Returns the class represented by the TestNode (which may be a wrapper around the real class)
        /// </summary>
        public object GetActualInstance()
        {
            return (representedObject==null?this:representedObject);
        }

        /// <summary>
        /// Creates context data on a node.  This is useful for overiding values for a specific branch of the tree.
        /// If it already exists it is cleared.
        /// </summary>
        public void CreateContextData()
        {
            ContextData=new Dictionary<string,object>();
        }

        /// <summary>
        /// Destroys context data on a node.  The context on the root node may not be destroyed
        /// </summary>
        public void DestroyContextData()
        {
            if (Parent==null)
            {
                throw new Exception("The root node's context data may not be destroyed.");
            }
            ContextData=null;
        }

        /// <summary>
        /// Searches ourself and then up the tree looking for a specifically named piece of data.
        /// Returns null if not found.
        /// </summary>
        public object GetContextData(string name)
        {
            TestNode cur=this;
            while (cur!=null)
            {
                if (cur.ContextData!=null)
                {
                    lock (cur.ContextData)
                    {
                        object data;
                        if (cur.ContextData.TryGetValue(name, out data))
                        {
                            return data;
                        }
                    }
                }

                cur=cur.Parent;
            }

            return null;
        }

        /// <summary>
        /// Sets data into the first context that is found from searching ourself and then up the tree.
        /// </summary>
        public void SetContextData(string name, object data)
        {
            TestNode cur=this;
            while (cur!=null)
            {
                if (cur.ContextData!=null)
                {
                    lock (cur.ContextData)
                    {
                        cur.ContextData[name]=data;
                        return;
                    }
                }

                cur=cur.Parent;
            }
        }

        /// <summary>
        /// Retrieves a flattened list of all nodes under this one, including itself.
        /// </summary>
        /// <param name="allNodes"></param>
        public void GetFlattenedSubtree(ref List<TestNode> allNodes)
        {
            allNodes.Add(this);
            if (children.Count != 0)
            {
                foreach (TestNode tn in Children)
                {
                    tn.GetFlattenedSubtree(ref allNodes);
                }
            }
        }

        #endregion //Data

        //ctors
        public TestNode()
        {
            Name = GetActualType().Name;
            LoadAttributes();
        }
        public TestNode(string name)
        {
            Name = name;
            LoadAttributes();
        }

        /// <summary>
        /// Creates a test node with the given children.
        /// </summary>
        /// <param name="name">The name of the test node.</param>
        /// <param name="children">The children to give the test node.</param>
        /// <param name="addFunctionalData">If true, adds functional data to the nodes.</param>
        /// <param name="addStressData">If true, adds stress data to the nodes.</param>
        /// <remarks>
        /// Attempting to pass the Children from another TestNode may not work, as the enumeration object
        /// may not function properly when its container is modified by the AddChild function.
        /// </remarks>
        public TestNode (string name, IEnumerable<TestNode> children, bool addFunctionalData, bool addStressData) : this(name)
        {
            foreach (TestNode node in children)
            {
                AddChild(node, addFunctionalData, addStressData);
            }
        }

        public TestNode(object containedObject)
        {
            representedType=containedObject.GetType();
            representedObject=containedObject;
            Name = GetActualType().Name;
            LoadAttributes();
        }

        #region Tree Generation and Searching

        /// <summary>
        /// Returns a list of all top level nodes, which have had all child nodes fully populated.
        /// </summary>
        public static TestNode GenerateNodeTree(string assemblyName)
        {
            //instantiate the assembly
            Assembly asm;
            if (assemblyName==null)
            {
                asm=Assembly.GetCallingAssembly();
                assemblyName=asm.FullName.Split(new char[]{','})[0];
            }
            else
            {
                try
                {
                    asm=AssemblyUtils.LoadAssemblyUsingDefaultMethod(assemblyName);
                }
                catch(Exception e)
                {
                    CoreGlobal.RO.Fatal("Failed to load assembly \""+assemblyName+"\": "+e);
                    return new TestNode("Failed To Load "+assemblyName);
                }
            }

            // trigger event
            try
            {
                CoreGlobal.TestNodeTreeSourceInfo si = new CoreGlobal.TestNodeTreeSourceInfo();
                si.Assembly = asm;
                si.AssemblyFile = assemblyName;
                CoreGlobal.OnTestNodeTreePreload(si);
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Warn("Exception calling the TestNodeTreePreload event:\n" + e);
            }

            //find and create a root node and populate it
            Type rootType=null;
            object []objTypes=asm.GetCustomAttributes(typeof(RootNodeAttribute), false);
            if (objTypes.Length>0)
            {
                rootType=((RootNodeAttribute)objTypes[0]).RootType;
            }

            TestNode root=null;
            if (rootType!=null)
            {
                try
                {
                    root=ConstructFromType(rootType);
                }
                catch (Exception e)
                {
                    CoreGlobal.RO.Fatal("Exception constructing a root node of type "+rootType+": "+e);
                    CoreGlobal.RO.Warn("A dummy root node will be made in place of the root that failed to construct.");

                    root=new TestNode(assemblyName);
                    root.isDummyContainer=true;
                }
            }

            if (root==null)
            {
                root=new TestNode(assemblyName);
            }

            root.Name=asm.GetName().Name; //root is always named after the assembly
            root.CreateContextData(); //the root always has context data

            try
            {
                root.PopulateNode(asm);

                if (root.ChildrenCount==0) //if none were found from an assembly top-level search, try searching my nested classes
                {
                    root.PopulateNode(null);
                }
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Fatal("Exception trying to populate children of the root node from "+assemblyName+": "+e);
            }

            root.DoPostProcessBranch();
            root.containingDll=assemblyName;

            try
            {
                CoreGlobal.CallTestNodeTreeLoaded(root);
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Warn("Exception calling the TestNodeTreeLoaded event:\n"+e);
            }

            return root;
        }

        /// <summary>
        /// This will be called once on all node instances after the full tree has been constructed and linked together.
        /// A node may use this to make changes to itself or its children.  This includes adding/removing children and changing data members.
        /// </summary>
        protected virtual void PostProcessBranchConstruction()
        {
        }

        /// <summary>
        /// Used to sort the compound cases.
        /// </summary>
        private int CompoundCaseComparison (CompoundCaseAttribute x, CompoundCaseAttribute y)
        {
            if (x.IsNumber && y.IsNumber)
            {
                if (x.Number == y.Number) { return 0; }
                return (x.Number < y.Number ? -1 : 1);
            }
            else if (x.IsNumber)
            {
                return -1;
            }
            else if (y.IsNumber)
            {
                return 1;
            }
            else
            {
                return string.Compare(x.Name, y.Name, true);
            }
        }

        //populates a node from either an assembly if one was provided, or the current type if not
        private void PopulateNode(Assembly asm)
        {
            //determine if we need to do compound expansion
            bool doCompExpansion=false;
            TestNode []instances=null;
            if (!hasUpdatedInstances)
            {
                //go over the attributes
                CompoundCaseAttribute []compCases=(CompoundCaseAttribute[])GetAttributes(typeof(CompoundCaseAttribute), false);

                // provide some stability and sense
                Array.Sort<CompoundCaseAttribute>(compCases, CompoundCaseComparison);

                foreach (CompoundCaseAttribute cca in compCases)
                {
                    TestNode_AddInstance(cca);
                }

                //now get the instances; we only expand if we have any
                instances=GenerateTestInstances();
                if (instances!=null && instances.Length>0)
                {
                    doCompExpansion=true;
                    isCompoundRoot=true;
                }
            }

            //
            if (doCompExpansion) //do compound expansion on the node if needed
            {
                foreach (TestNode tni in instances)
                {
                    AddChild(tni, false, false);
                }
            }
            else //search us for children
            {
                //check all our nested types for other nodes
                bool allowNestedType=true;
                Type[] eTypes;
                if (asm!=null)
                {
                    allowNestedType=false;

                    try
                    {
                        eTypes=asm.GetTypes();
                    }
                    catch (ReflectionTypeLoadException rle)
                    {
                        CoreGlobal.RO.Warn("Not all types in "+asm.FullName+" could be loaded.");
                        eTypes=rle.Types;
                    }
                }
                else
                {
                    eTypes=ReflectionUtils.GetNestedTypesInInheritanceTree(GetActualType(), BindingFlags.NonPublic|BindingFlags.Public);
                }

                foreach (Type t in eTypes)
                {
                    try
                    {
                        if (t!=null && ((allowNestedType || (!allowNestedType && !t.IsNested))))
                        {
                            //to be picked up, it must have either [TestCase], [TestGroup], or [StressTest]
                            bool isGroup = false;
                            bool isFunc = false;
                            bool isStress = false;
                            object[] custattr = t.GetCustomAttributes(false);

                            for (int i = 0; i < custattr.Length; ++i)
                            {
                                object o = custattr[i];
                                if (!isGroup && (o is TestGroupAttribute))
                                {
                                    isGroup = true;
                                    continue;
                                }
                                if (!isFunc && (o is TestCaseAttribute))
                                {
                                    isFunc = true;
                                    continue;
                                }
                                if (!isStress && (o is StressTestAttribute))
                                {
                                    isStress = true;
                                    continue;
                                }
                            }

                            if (isGroup || isFunc || isStress)
                            {
                                //warn about the impossible - you can't be both a group and a test
                                if (isGroup && (isFunc || isStress))
                                {
                                    CoreGlobal.RO.Warn("Node "+t.FullName+" is trying to be both a group and a test case.  It will act like a group only.");
                                    isFunc=false;
                                    isStress=false;
                                }

                                TestNode newNode;
                                try
                                {
                                    newNode=ConstructFromType(t);
                                }
                                catch (Exception e)
                                {
                                    string useNames=(isGroup?"group":"");
                                    if (isFunc)
                                    {
                                        useNames+=(useNames.Length>0?", ":"")+"functional";
                                    }
                                    if (isStress)
                                    {
                                        useNames+=(useNames.Length>0?", ":"")+"stress";
                                    }

                                    CoreGlobal.RO.Fatal("Exception trying to create a TestNode("+useNames+") for type "+t.FullName+(asm!=null?" in "+asm.FullName:"")+":\n"+e);

                                    if (isGroup)
                                    {
                                        CoreGlobal.RO.Warn("A dummy group node will be made in place of the group that failed to construct.");
                                        newNode=new TestNode(t.Name);
                                        newNode.representedType=t;
                                        newNode.representedObject=null;
                                        newNode.isDummyContainer=true;
                                        newNode.LoadAttributes(); //Normally this is called by the constructor, but the type's constructor failed in this case so call it manually
                                    }
                                    else
                                    {
                                        continue;
                                    }
                                }

                                //add it
                                AddChild(newNode, isFunc, isStress);
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        CoreGlobal.RO.Warn("Unhandled exception in "+asm.FullName+" for type "+t+":\n"+e.ToString());
                    }
                }

                //check all our nested functions for cases
                foreach (MethodInfo mi in GetActualType().GetMethods())
                {
                    bool isFunc = false;
                    bool isStress = false;
                    object[] custattr = mi.GetCustomAttributes(false);

                    for (int i = 0; i < custattr.Length; ++i)
                    {
                        object o = custattr[i];
                        if (!isFunc)
                        {
                            if (o is TestCaseAttribute) { isFunc = true; continue; }
                        }
                        if (!isStress)
                        {
                            if (o is StressTestAttribute) { isStress = true; continue; }
                        }
                    }

                    if (isFunc || isStress)
                    {
                        //make a function container node for it
                        object testNodeDelegate=null;
                        if (mi.IsStatic)
                        {
                            testNodeDelegate=Delegate.CreateDelegate(typeof(TestNodeFunction.TestNodeDelegateTestNode), mi, false);
                            if (testNodeDelegate==null)
                            {
                                testNodeDelegate=Delegate.CreateDelegate(typeof(TestNodeFunction.TestNodeDelegateVoid), mi, false);
                            }
                        }
                        else
                        {
                            if (!isDummyContainer)
                            {
                                testNodeDelegate=Delegate.CreateDelegate(typeof(TestNodeFunction.TestNodeDelegateTestNode), GetActualInstance(), mi.Name, false, false);
                                if (testNodeDelegate==null)
                                {
                                    testNodeDelegate=Delegate.CreateDelegate(typeof(TestNodeFunction.TestNodeDelegateVoid), GetActualInstance(), mi.Name, false, false);
                                }
                            }
                            else
                            {
                                CoreGlobal.RO.Fatal("Unable to create a function-declared test named "+mi.Name+" in "+GetActualType().FullName+", because we do not have an instance of the group.");
                            }
                        }

                        if (testNodeDelegate!=null)
                        {
                            TestNodeFunction newNode=new TestNodeFunction(testNodeDelegate, mi, mi.Name);

                            //link it in
                            AddChild(newNode, isFunc, isStress);
                        }
                        else
                        {
                            CoreGlobal.RO.Fatal("Unabled to create a test case for function "+mi.Name+" because it does not have the correct signature.");
                        }
                    }
                }
            }

            //populate our children.
            LinkedListNode<TestNode> node = children.First;
            while (node != null)
            {
                try
                {
                    node.Value.PopulateNode(doCompExpansion?asm:null);
                }
                catch (Exception e)
                {
                    CoreGlobal.RO.Fatal("Exception trying to populate children of node "+node.Value.FullName+": "+e);
                }
                node = node.Next;
            }

            //if I have children, I may need type-specific nodes on myself
            if (children.Count>0)
            {
                if (FunctionalData==null && SearchForFunctionalChildren())
                {
                    FunctionalData=new FunctionalNodeData(this);
                }
                if (StressData==null && SearchForStressChildren())
                {
                    StressData=new StressNodeData(this);
                }
            }
        }

        //searches children for the existance of type-specific nodes
        private bool SearchForFunctionalChildren()
        {
            if (FunctionalData!=null)
                return true;

            foreach (TestNode child in Children)
            {
                if (child.SearchForFunctionalChildren())
                    return true;
            }

            return false;
        }
        private bool SearchForStressChildren()
        {
            if (StressData!=null)
                return true;

            foreach (TestNode child in Children)
            {
                if (child.SearchForStressChildren())
                    return true;
            }

            return false;
        }

        //calls postprocess on all nodes in a tree
        private void DoPostProcessBranch()
        {
            try
            {
                PostProcessBranchConstruction();
            }
            catch (Exception e)
            {
                CoreGlobal.RO.Error("Exception post-processing tree construction for node "+FullName+": "+e);
            }

            foreach (TestNode child in Children)
            {
                child.DoPostProcessBranch();
            }
        }

        /// <summary>
        /// Generates a copy of the node without sharing references.
        /// This new node is not immediately linked into any tree.
        /// </summary>
        public TestNode Clone()
        {
            TestNode n=(TestNode)this.MemberwiseClone();

            //linkage in the tree should not be implicitely shared
            n.children=new LinkedList<TestNode>();
            n.parent=null;

            //tagging, functional-specific and stress-specific properties should copied, not be shared
            if (FunctionalData!=null) n.FunctionalData=FunctionalData.Clone(n);
            if (StressData!=null) n.StressData=StressData.Clone(n);
            n.TaggingData=TaggingData.Clone(n);

            //copy known reference types in the base
            n.oneTimeSetupTypePerformed=(bool[])oneTimeSetupTypePerformed.Clone();

            return n;
        }

        /// <summary>
        /// Constructs a Clone() of this node, and also of all child nodes, which are linked back together as a branch of a new tree.
        /// </summary>
        public TestNode CloneBranch()
        {
            TestNode newNode=Clone();
            foreach (TestNode child in Children)
            {
                newNode.AddChild(child.CloneBranch(), child.FunctionalData!=null, child.StressData!=null);
            }
            return newNode;
        }

        /// <summary>
        /// Obliterates the node and all of its children
        /// </summary>
        public virtual void Dispose()
        {
            //
            foreach (TestNode child in Children)
            {
                child.Dispose();
            }

            //call one time cleanup
            for (int rt=0; rt<(int)RUN_TYPE.RUN_TYPE_COUNT; ++rt)
            {
                if (oneTimeSetupTypePerformed[rt])
                {
                    OneTimeCleanup((RUN_TYPE)rt);
                }
            }
        }

        /// <summary>
        /// Constructs a basic node with no linkage and no use-specific data from a type.
        /// If the type isn't derived from TestNode, it will be wrapped as a fake group.
        /// </summary>
        public static TestNode ConstructFromType(Type t)
        {
            //call the default constructor to instantiate it
            ConstructorInfo con=t.GetConstructor(Type.EmptyTypes);
            if(con==null)
            {
                throw new Exception("Could not create a TestNode because there is no default constructor for type "+t.FullName);
            }
            object obj=con.Invoke(Type.EmptyTypes);

            //either return that or wrap it
            if (t.IsSubclassOf(typeof(TestNode)))
            {
                return (TestNode)obj;
            }
            else
            {
                return new TestNode(obj);
            }
        }

        /// <summary>
        /// Adds a child node to this node's children.
        /// It optionally adds stress/functional-specific data to the node as well (if it does not already exist).
        /// Only valid during construction of a node or before that node's children have started populating.
        /// </summary>
        protected virtual void AddChild(TestNode n, bool addFunctionalData, bool addStressData)
        {
            //verify that we do not already have a child by that name
            foreach (TestNode kid in Children)
            {
                if (kid.Name.ToLower() == n.Name.ToLower())
                {
                    CoreGlobal.RO.Fatal("Failed add a child node named " + n.Name + " to " + FullName + ", because it already has a child by that name.");
                    return;
                }
            }

            //add it
            if (n.parent != null)
            {
                n.parent.children.Remove(this);
            }

            n.parent = this;
            this.children.AddLast(n);

            //set up it's type-specific data
            if (addFunctionalData && n.FunctionalData==null)
            {
                n.FunctionalData=new FunctionalNodeData(n);
            }

            if (addStressData && n.StressData==null)
            {
                n.StressData=new StressNodeData(n);
            }
        }

        /// <summary>
        /// Adds a child node to this node's children.
        /// It optionally adds functional-specific data to the node as well (if it does not already exist).
        /// Only valid during construction of a node or before that node's children have started populating.
        /// </summary>
        protected void AddChild(TestNode n)
        {
            AddChild(n, true, false);
        }

        /// <summary>
        /// Removes a child from this node.
        /// Only valid during construction of a node or before that node's children have started populating.
        /// </summary>
        protected void RemoveChild(TestNode child)
        {
            if (!children.Remove(child))
            {
                throw new Exception("Attempt to remove child "+child.FullName+" that was not found inside "+FullName);
            }

            child.parent=null;
        }

        /// <summary>
        /// Searches a tree for a node based on it's name.
        /// </summary>
        public static TestNode FindNode(TestNode rootNode, string fullNameToSearch)
        {
            string []nodeNameParts=fullNameToSearch.Split(new char []{'.'});
            return rootNode.InternalSearchTree(nodeNameParts,0);
        }

        //Helper used in searching the tree for a node
        private TestNode InternalSearchTree(string []nameParts, int partsIndex)
        {
            if (Name==nameParts[partsIndex]) //it's either me or inside of me
            {
                if (partsIndex<nameParts.Length-1) //there's more to go, so it's a child
                {
                    foreach (TestNode tn in Children)
                    {
                        TestNode found=tn.InternalSearchTree(nameParts, partsIndex+1);
                        if (found!=null)
                        {
                            return found;
                        }
                    }
                }
                else //it's me!
                {
                    return this;
                }
            }

            return null;
        }

        #region Test Node Instancing

        /// <summary>
        /// This can optionally be implemented to manually tweak how instances are generated.
        /// It is passed the list of instances that were specified from attributes.  You can then add or remove from this list.
        /// TODO: This list was meant to be a "linked" list, not a vector.  It would be a breaking change now though...
        /// </summary>
        protected virtual void EditInstances(ref System.Collections.Generic.List<CompoundCaseAttribute> instances)
        {
        }

        //Generate a TestNode for every instance the test represents.
        private TestNode[] GenerateTestInstances()
        {
            //ask them to update the list if we haven't yet
            lock (testNodeInstances)
            {
                if (!hasUpdatedInstances)
                {
                    hasUpdatedInstances=true;
                    try
                    {
                        EditInstances(ref testNodeInstances);
                    }
                    catch (Exception e)
                    {
                        //just swallow it and use what we got
                        CoreGlobal.RO.Fatal("Call to a EditInstances on Node "+FullName+" threw: "+e);
                    }

                    //resolve duplicate names
                    foreach (CompoundCaseAttribute cc1 in testNodeInstances)
                    {
                        int dupeNum=0;
                        foreach (CompoundCaseAttribute cc2 in testNodeInstances)
                        {
                            if (cc1==cc2) continue;

                            if (cc1.Name==cc2.Name)
                            {
                                CoreGlobal.RO.Warn("Compound Node " + Name + " has a duplicate instance name: " + cc1.Name + ".  The duplicate has been renamed.");
                                cc2.Name+=" " + ++dupeNum;
                            }
                        }
                    }
                }
            }

            //generate
            if (testNodeInstances.Count<=0)
            {
                return null;
            }

            TestNode []tbList=new TestNode[testNodeInstances.Count];
            int tbNum=0;
            foreach (CompoundCaseAttribute cc in testNodeInstances)
            {
                tbList[tbNum]=CloneBranch();
                tbList[tbNum].Name = cc.Name;
                tbList[tbNum].MyValues=cc.Values;
                if (tbList[tbNum].FunctionalData != null && cc.BugID != -1)
                {
                    tbList[tbNum].FunctionalData.BugID = cc.BugID;

                    if (cc.BugDatabase != null)
                    {
                        tbList[tbNum].FunctionalData.BugDatabase = cc.BugDatabase;
                    }
                }
                if (tbList[tbNum].FunctionalData != null && cc.Timeout != System.Threading.Timeout.Infinite)
                {
                    tbList[tbNum].FunctionalData.Timeout = cc.Timeout;
                }

                string []instanceTags=cc.Tags.Split(new char[]{';'});
                foreach (string tag in instanceTags)
                {
                    if (tag.Trim().Length>0)
                    {
                        tbList[tbNum].TaggingData.AddTag(tag);
                    }
                }

                ++tbNum;
            }

            //i should not actually have any children at this point; soon I'll have the instances I just made
            while (children.Count>0)
            {
                RemoveChild(children.First.Value);
            }

            return tbList;
        }

        //
        private bool hasUpdatedInstances=false;
        private System.Collections.Generic.List<CompoundCaseAttribute> testNodeInstances=new System.Collections.Generic.List<CompoundCaseAttribute>();
        private bool isCompoundRoot=false;

        //Should only be called by TestNode - adds an instance to the instance list during expansion
        private void TestNode_AddInstance(CompoundCaseAttribute instance)
        {
            testNodeInstances.Add(instance);

            if (hasUpdatedInstances) //should never happen, just here for sanity
            {
                CoreGlobal.RO.Warn("Instance added to a CompoundTest '" + FullName + "' after the instances were already instantiated.  The new instance won't be used.");
            }
        }

        #endregion //Test Node Instancing

        #endregion //Tree Generation and Searching

        #region Execution

        /// <summary>
        /// Called before Run is called and before child nodes are run.
        /// </summary>
        public virtual void PreRun() //SOON TO BE RENAMED to: Setup()
        {
        }
        /// <summary>
        /// Called before Run is called and before child nodes are run.
        /// You may optionally implement this INSTEAD of the parameterless PreRun.
        /// </summary>
        public virtual void PreRun(RUN_TYPE runType) //SOON TO BE RENAMED to: Setup()
        {
            PreRun();
        }

        /// <summary>
        /// Called after Run has been called and after child nodes have run.
        /// </summary>
        public virtual void PostRun() //SOON TO BE RENAMED to: Cleanup()
        {
        }
        /// <summary>
        /// Called after Run has been called and after child nodes have run.
        /// You may optionally implement this INSTEAD of the parameterless PostRun.
        /// </summary>
        public virtual void PostRun(RUN_TYPE runType) //SOON TO BE RENAMED to: Cleanup()
        {
            PostRun();
        }

        /// <summary>
        /// Similar to and called before Setup, except it is normally only ever called once.
        /// </summary>
        public virtual void OneTimeSetup()
        {
        }
        /// <summary>
        /// Similar to and called before Setup, except it is normally only ever called once.
        /// You may optionally implement this INSTEAD of the parameterless OneTimeSetup.  It may be called once for each type.
        /// </summary>
        public virtual void OneTimeSetup(RUN_TYPE runType)
        {
            if (!isOneTimeSetupPerformed)
            {
                isOneTimeSetupPerformed=true;
                OneTimeSetup();
            }
        }

        /// <summary>
        /// Similar to and called after Cleanup, except it is normally only ever called once.
        /// </summary>
        public virtual void OneTimeCleanup()
        {
        }
        /// <summary>
        /// Similar to and called after Cleanup, except it is normally only ever called once.
        /// You may optionally implement this INSTEAD of the parameterless OneTimeCleanup.  It may be called once for each type.
        /// </summary>
        public virtual void OneTimeCleanup(RUN_TYPE runType)
        {
            if (isOneTimeSetupPerformed)
            {
                isOneTimeSetupPerformed=false;
                OneTimeCleanup();
            }
        }

        /// <summary>
        /// Called to execute the test.
        /// </summary>
        public virtual void Run()
        {
            throw new System.NotImplementedException("Run method must be implemented in the derived class.");
        }
        /// <summary>
        /// Called to execute the test.
        /// You may optionally implement this INSTEAD of the parameterless Run.
        /// </summary>
        public virtual void Run(RUN_TYPE runType)
        {
            Run();
        }

        /// <summary>
        /// Functional:
        /// This is called when a functional run for a suite is started and before Initialize.
        /// </summary>
        virtual public bool Prerequisites(ref Dictionary<string, bool> data)
        {
            return true;
        }

        // --

        //the schedulers should call this to handle perform the OneTimeSetup if needed and also the PreRun.
        //if PreRun is called, PostRun MUST also be.
        public void Scheduler_DoPreRun(RUN_TYPE runType)
        {
            if (isCompoundRoot)
            {
                return;
            }

            int curPreRunCount=System.Threading.Interlocked.Increment(ref preRunCount);
            if (curPreRunCount>1) //someone else has already done
            {
                return;
            }

            if (!oneTimeSetupTypePerformed[(int)runType])
            {
                oneTimeSetupTypePerformed[(int)runType]=true;
                OneTimeSetup(runType);
            }

            PreRun(runType);

            foreach (TestSetupDelegate sd in TestSetupMethods)
            {
                sd();
            }
        }

        //the schedulers should call this to perform PostRun.
        public void Scheduler_DoPostRun(RUN_TYPE runType)
        {
            if (isCompoundRoot)
            {
                return;
            }

            int curPreRunCount=System.Threading.Interlocked.Decrement(ref preRunCount);
            if (curPreRunCount>0) //someone else is still running
            {
                return;
            }

            foreach (TestTearDownDelegate td in TestTearDownMethods)
            {
                td();
            }

            PostRun(runType);
        }

        #endregion //Execution
    }
    #endregion //TestNode - The basic unit of life, the universe, everything

    #region TestNode Wrappers

    /// <summary>
    /// Wrap a method that represents a test case and present it as a TestNode
    /// </summary>
    public class TestNodeFunction: TestNode
    {
        public delegate void TestNodeDelegateVoid();
        public delegate void TestNodeDelegateTestNode(TestNode thisNode);

        //testCase must either be TestNodeDelegateVoid or TestNodeDelegateTestNode
        public TestNodeFunction(object testCase, MemberInfo minfo, string name)
        {
            if (testCase is TestNodeDelegateTestNode)
            {
                testCaseTestNode=(TestNodeDelegateTestNode)testCase;
            }
            else if (testCase is TestNodeDelegateVoid)
            {
                testCaseVoid=(TestNodeDelegateVoid)testCase;
            }
            else
            {
                throw new System.Exception("testCase must either be TestNodeDelegateVoid or TestNodeDelegateTestNode.");
            }

            mi = minfo;
            Name = name;

            LoadAttributes();
        }

        public override void Run()
        {
            if (testCaseTestNode!=null)
            {
                testCaseTestNode(this);
            }
            else
            {
                testCaseVoid();
            }
        }

        public override bool HasAttribute(Type t)
        {
            if (mi==null) //not constructed yet
            {
                return false;
            }

            return mi.GetCustomAttributes(t, false).Length > 0;
        }

        public override object[] GetAttributes(Type t, bool inherited)
        {
            if (mi==null) //not constructed yet
            {
                return new object[0];
            }

            return mi.GetCustomAttributes(t, false);
        }

        private TestNodeDelegateVoid testCaseVoid;
        private TestNodeDelegateTestNode testCaseTestNode;
        private MemberInfo mi;
    }

    #endregion //TestNode Wrappers

    #region AsyncStressTestNode

    /// <summary>
    /// A stress base for doing asynchronous tests.  Derived classes must implement their Begin function
    /// in a thread safe manner, as only one actual object will ever be created.
    /// The Run function allows the async tests to run synchronously if the scheduler does not
    /// have support for async tests.
    /// </summary>
    public abstract class AsyncStressTestNode: TestNode
    {
        /// <summary>
        /// An object that may be useful for debugging and will be used for running synchronously.
        /// </summary>
        public class AsyncStressTracking
        {
            public long ID = 0;
            public ManualResetEvent WaitEvent = null;
            public object ExternalState = null;
            public long StartTime = Timing.QueryPerformanceCounter();

            /// <summary>
            /// The ID value position, each tracker gets its own number until we wrap.
            /// </summary>
            protected static long IDVal = 0;

            public AsyncStressTracking ()
            {
                ID = Interlocked.Increment(ref IDVal);
            }

            public AsyncStressTracking (object state)
            {
                ID = Interlocked.Increment(ref IDVal);
                ExternalState = state;
            }
        }

        #region Sync Functions

        /// <summary>
        /// The maximum time to wait when running synchronously.
        /// </summary>
        public static int MaximumWaitTimeMilliseconds = 110000;

        /// <summary>
        /// The Run function allows the async tests to run synchronously if the scheduler does not
        /// have support for async tests.
        /// </summary>
        /// <returns>The result of running the test.</returns>
        public sealed override void Run()
        {
            AsyncStressTracking tracker = new AsyncStressTracking();
            tracker.WaitEvent = GetWaitEvent();

            Begin(tracker);

            tracker.WaitEvent.WaitOne(MaximumWaitTimeMilliseconds, false);
            ReleaseWaitEvent(tracker.WaitEvent);
        }

        /// <summary>
        /// The queue of ManualResetEvents to be used when running synchronously.
        /// </summary>
        private Queue<ManualResetEvent> WaitEventQ = new Queue<ManualResetEvent>();

        /// <summary>
        /// Gets a ManualResetEvent from the queue, or creates one if it is empty.
        /// </summary>
        /// <returns>A ManualResetEvent.</returns>
        private ManualResetEvent GetWaitEvent ()
        {
            lock (WaitEventQ)
            {
                if (WaitEventQ.Count == 0)
                {
                    return new ManualResetEvent(false);
                }
                else
                {
                    ManualResetEvent mre = WaitEventQ.Dequeue();
                    mre.Reset();
                    return mre;
                }
            }
        }

        /// <summary>
        /// Returns a ManualResetEvent to the queue.
        /// </summary>
        /// <param name="mre">The ManualResetEvent to return.</param>
        private void ReleaseWaitEvent (ManualResetEvent mre)
        {
            if (mre == null)
            {
                return;
            }

            lock (WaitEventQ)
            {
                WaitEventQ.Enqueue(mre);
            }
        }

        #endregion

        #region Async Functions

        /// <summary>
        /// The main entry point for external callers that are aware of AsyncStressTestBase.
        /// </summary>
        /// <param name="state">A state object that will be passed back to the external caller.</param>
        public void Begin (object state)
        {
            Begin(new AsyncStressTracking(state));
        }

        /// <summary>
        /// This is the entry point for the test case.  Remember that it must be thread safe.
        /// All tests should call End to report the result of running the test.
        /// </summary>
        /// <param name="tracker">The state object used to track this test run.</param>
        public abstract void Begin (AsyncStressTracking tracker);

        /// <summary>
        /// The delegate type that is used to notify the scheduler of the async test completing.
        /// </summary>
        /// <param name="state">A state object that will be passed back to the external caller.</param>
        /// <param name="result">The result of running the test.</param>
        /// <param name="exc">The exception, if any, that occured.</param>
        /// <param name="startTime">The time the test was started (from QueryPerformanceCounter).</param>
        public delegate void AsyncCompletion (object state, Exception exc, long startTime);

        /// <summary>
        /// The function that will be called by the test to report its result.
        /// The scheduler should set this value on startup to receive callbacks.
        /// </summary>
        public static AsyncCompletion AsyncFinish = null;

        /// <summary>
        /// Reports the test result given to it.
        /// </summary>
        /// <param name="result">The result of running the test.</param>
        /// <param name="tracker">The state object used to track this test run.</param>
        public void End (AsyncStressTracking tracker)
        {
            End(null, tracker);
        }

        /// <summary>
        /// Reports the test result and updates the tracker.
        /// </summary>
        /// <param name="result">The result of running the test.</param>
        /// <param name="exc">The exception that occured.</param>
        /// <param name="tracker">The state object used to track this test run.</param>
        public void End (Exception exc, AsyncStressTracking tracker)
        {
            if (tracker.WaitEvent != null)
            {
                if (!(tracker.WaitEvent.Set()))
                {
                    CoreGlobal.RO.Error("Could not set the event wait handle for run {0}, that thread will probably be permanently locked.");
                }

                // this means we are in sync mode, so no need to call back to AsyncFinish
                return;
            }

            if (AsyncFinish == null)
            {
                CoreGlobal.RO.Error("No AsyncFinish function is defined, AsynStressTests will not be correctly " +
                    "reporting results.");
            }
            else
            {
                AsyncFinish(tracker.ExternalState, exc, tracker.StartTime);
            }
        }

        #endregion
    }

    #endregion //AsyncStressTestNode

    #region Functional-Specific Data
    /// <summary>
    /// Data about a node that is specific to functional tests.
    /// Note that if A node has functional data, its parent is guarenteed to also.
    /// </summary>
    public class FunctionalNodeData
    {
        //public properties
        public TestNode Owner;
        public bool Ignored = false;
        public int ChildrenAsyncGroupDefault=-1; //default AsyncGroup for children that don't specify
        public bool ApplyChildrenAsyncGroupToAllDescendents = false; // causes ChildrenAsyncGroupDefault to apply deeper than one level
        public int DirectAsyncGroup=-1; //my direct value, not my derived value
        public Runner.FunctionalSchedulerNodeData SchedulerData; //If we ever add a second functional scheduler, this will become an object.
        public uint ChildrenMaxParallelThreads = 64;
        public uint ChildrenParallelThreadDelay = 10; //in ms
        public int BugID = 0;
        public string BugDatabase = null;
        public int Timeout = System.Threading.Timeout.Infinite; 
        public Type ExpectedException = null;
        public bool AllowRetries = true;
        public List<string> Dependencies=new List<string>();
        public bool AtomicGroup; //applicable to group nodes only - whether all children must be enabled/disabled together

        //data only touchable through accessors
        private bool enabled = false;

        //accessors
        public bool IsInAtomicGroup
        {
            get
            {
                if (Owner.Parent!=null)
                {
                    if (Owner.Parent.FunctionalData.AtomicGroup)
                    {
                        return true;
                    }
                    return Owner.Parent.FunctionalData.IsInAtomicGroup;
                }
                return false;
            }
        }

        public bool Enabled
        {
            get { return enabled; }
            set
            {
                enabled=value;

                //if I'm inside an atomic group, changing me changes my whole atomic group
                if (IsInAtomicGroup)
                {
                    //work up the tree changing anything not in our branch
                    TestNode ignoreNode=Owner; //the branch we exist in we ignore
                    TestNode containingNode=Owner.Parent;
                    while (containingNode!=null && ignoreNode.FunctionalData.IsInAtomicGroup)
                    {
                        foreach (TestNode sibling in containingNode.Children)
                        {
                            if (sibling.FunctionalData!=null && sibling.FunctionalData.Enabled!=value && sibling!=ignoreNode)
                            {
                                sibling.FunctionalData.Enabled=value;
                            }
                        }

                        ignoreNode=containingNode;
                        containingNode=containingNode.Parent;
                    }
                }

                //set all children too
                foreach (TestNode child in Owner.Children)
                {
                    if (child.FunctionalData!=null)
                    {
                        child.FunctionalData.Enabled=value;
                    }
                }

                //if enabling, then enable parent's exact node up the tree
                if (value && Owner.Parent!=null && !Owner.Parent.FunctionalData.enabled)
                {
                    TestNode parentNode=Owner.Parent;
                    while (parentNode!=null)
                    {
                        parentNode.FunctionalData.enabled=true;
                        parentNode=parentNode.Parent;
                    }
                }

                //If me or my parents have nothing enabled, disable them
                if (!value)
                {
                    TestNode parentNode=Owner.Parent;
                    while (parentNode!=null && parentNode.ChildrenCount>0)
                    {
                        bool hasEnabledChild=false;
                        foreach (TestNode child in parentNode.Children)
                        {
                            if (child.FunctionalData!=null && child.FunctionalData.Enabled)
                            {
                                hasEnabledChild=true;
                                break;
                            }
                        }
                        if (!hasEnabledChild)
                        {
                            parentNode.FunctionalData.enabled=false;
                        }
                        else
                        {
                            break;
                        }
                        parentNode=parentNode.Parent;
                    }
                }
            }
        }

        public int AsyncGroup
        {
            get
            {
                //my value takes precedence, else we use our parent's default for us
                if (DirectAsyncGroup>=0)
                {
                    return DirectAsyncGroup;
                }
                else if (Owner.Parent!=null && Owner.Parent.FunctionalData.ChildrenAsyncGroupDefault>0)
                {
                    return Owner.Parent.FunctionalData.ChildrenAsyncGroupDefault;
                }
                else if (Owner.Parent != null)
                {
                    TestNode ancestor = Owner.Parent.Parent;

                    while (ancestor != null)
                    {
                        if (ancestor.FunctionalData.ApplyChildrenAsyncGroupToAllDescendents &&
                            ancestor.FunctionalData.ChildrenAsyncGroupDefault > 0)
                        {
                            return ancestor.FunctionalData.ChildrenAsyncGroupDefault;
                        }

                        ancestor = ancestor.Parent;
                    }
                }

                return 0;
            }
            set
            {
                DirectAsyncGroup=value;
            }
        }

        public FunctionalNodeData(TestNode owner)
        {
            Owner=owner;

            //pull initial settings from attributes
            object []attr=owner.GetAttributes(typeof(TestCaseAttribute));
            if (attr.Length>0)
            {
                TestCaseAttribute tca=(TestCaseAttribute)attr[0];
                //BugID=tca.BugID;
                //BugDatabase=tca.BugDatabase;
                ExpectedException=tca.ExpectedException;
                Timeout = (tca.Timeout >= 0 ? tca.Timeout : System.Threading.Timeout.Infinite);
            }

            GetBugInfo(owner);

            if (Timeout == System.Threading.Timeout.Infinite)
            {
                Timeout = (int)TimeSpan.FromMinutes(30).TotalMilliseconds;       // 30mins
            }
            else if(Timeout == 0)
            {
                Timeout = System.Threading.Timeout.Infinite;
            }

            Ignored=owner.HasAttribute(typeof(IgnoreAttribute));

            AtomicGroup=owner.HasAttribute(typeof(AtomicBranchAttribute));

            AllowRetries=!owner.HasAttribute(typeof(DoNotRetryAttribute));

            attr=owner.GetAttributes(typeof(AsyncGroupAttribute));
            if (attr.Length>0)
            {
                AsyncGroupAttribute aga=(AsyncGroupAttribute)attr[0];
                DirectAsyncGroup=aga.AsyncGroup;
                ChildrenAsyncGroupDefault=aga.ChildrenAsyncGroup;
                ApplyChildrenAsyncGroupToAllDescendents = aga.ApplyToAllDescendents;
            }

            attr=owner.GetAttributes(typeof(AsyncThreadCountAttribute));
            if (attr.Length>0)
            {
                AsyncThreadCountAttribute atca=(AsyncThreadCountAttribute)attr[0];
                ChildrenMaxParallelThreads=atca.ThreadCount;
            }

            attr=owner.GetAttributes(typeof(AsyncThreadDelayAttribute));
            if (attr.Length>0)
            {
                AsyncThreadDelayAttribute atca=(AsyncThreadDelayAttribute)attr[0];
                ChildrenParallelThreadDelay=atca.ThreadDelay;
            }

            attr=owner.GetAttributes(typeof(RunDependencyAttribute));
            for (int i=0; i<attr.Length; ++i)
            {
                RunDependencyAttribute rda=(RunDependencyAttribute)attr[i];
                Dependencies.Add(rda.Dependency);
            }
        }

        public FunctionalNodeData Clone(TestNode owner)
        {
            FunctionalNodeData newData=(FunctionalNodeData)this.MemberwiseClone();
            newData.Owner=owner;

            return newData;
        }

        public void GetBugInfo(TestNode node)
        {
            TestNode currNode = node;

            while (currNode != null)
            {
                // Check the TestCase attribute
                TestCaseAttribute testCaseAttribute = currNode.GetAttribute<TestCaseAttribute>();
                if (testCaseAttribute != null)
                {
                    BugID = testCaseAttribute.BugID;
                    BugDatabase = testCaseAttribute.BugDatabase;

                    // If this Bug ID has been set break out of the look
                    if (BugID != 0)
                    {
                        break;
                    }
                }

                /*
                TestGroupAttribute testGroupAttribute = currNode.GetAttribute<TestGroupAttribute>();
                if (testGroupAttribute != null)
                {
                    BugID = testGroupAttribute.BugID;
                    BugDatabase = testGroupAttribute.BugDatabase;

                    if (BugID != 0)
                    {
                        break;
                    }
                }
                 */

                currNode = currNode.Parent;
            }
        }
    }
    #endregion //Functional-Specific Data

    #region Stress-Specific Data
    /// <summary>
    /// Data about a node that is specific to stress tests.
    /// </summary>
    public class StressNodeData
    {
        public TestNode Owner;
        public bool  AlwaysInstantiate = false;
        public float Priority  = 0;
        public float TargetTPS = 0;

        public struct ValidationData
        {
            public float MinTotalTPS;
            public float MinRunningTPS;
            public int MaxFailed;
            public int MinPassed;

            public ValidationData(XmlNode jobNode)
            {
                MinTotalTPS = XmlUtil.GetAttributeValue(jobNode, "MinTotalTPS", 0.0f);
                MinRunningTPS = XmlUtil.GetAttributeValue(jobNode, "MinRunningTPS", 0.0f);
                MaxFailed = XmlUtil.GetAttributeValue(jobNode, "MaxFailed", Int32.MaxValue);
                MinPassed = XmlUtil.GetAttributeValue(jobNode, "MinPassed", 0);
            }
        };

        public ValidationData Validation;

        public enum StressRunStatus
        {
            NotStarted,
            PreRunInProgress,
            PreRunFailed,
            Runnable
        };

        public volatile StressRunStatus RunStatus=StressRunStatus.NotStarted;

        public object RunStatusLock=new object();

        //
        public StressNodeData(TestNode owner)
        {
            Owner=owner;

            //from StressTest
            object []attr=owner.GetAttributes(typeof(StressTestAttribute));
            if (attr.Length>0)
            {
                StressTestAttribute sta=(StressTestAttribute)attr[0];
                TargetTPS=sta.TargetTPS;
                Priority=sta.Priority;
            }

            Validation.MinTotalTPS = 0;
            Validation.MinRunningTPS = 0;
            Validation.MaxFailed = Int32.MaxValue;
            Validation.MinPassed = 0;

            //
            AlwaysInstantiate=owner.HasAttribute(typeof(StressInstantiateAttribute));
        }

        public StressNodeData Clone(TestNode owner)
        {
            StressNodeData newData=(StressNodeData)this.MemberwiseClone();
            newData.Owner=owner;

            return newData;
        }
    }
    #endregion //Stress-Specific Data

}
