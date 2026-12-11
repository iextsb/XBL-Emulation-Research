namespace ServerTestFramework
{
    [StressInstantiate]
    public abstract class TestBase: TestNodeLive
    {
        public TEST_RESULTS ResultCode=TEST_RESULTS.NOT_EXECUTED;

        public TestBase()
        {
        }
        public TestBase(string name): base(name)
        {
        }

        protected virtual void Execute()
        {
        }

        public sealed override void Run()
        {
            ResultCode=TEST_RESULTS.FAILED;

            Execute();

            if (ResultCode==TEST_RESULTS.FAILED)
            {
                throw new UnexpectedTestResultException(FullName+" set result to FAILED.");
            }
            else if (ResultCode==TEST_RESULTS.NOT_EXECUTED)
            {
                throw new DidNotExecuteException(FullName+" set result to NOT_EXECUTED.");
            }
        }

        public override void Run(RUN_TYPE rt)
        {
            if (rt==RUN_TYPE.FUNCTIONAL)
            {
                Global.RO.Warn("TestBase is deprecated.  Please update "+FullName+" to use TestNode instead.");
            }

            base.Run(rt);
        }
    }
}
