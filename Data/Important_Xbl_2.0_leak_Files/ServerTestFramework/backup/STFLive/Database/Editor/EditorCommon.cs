
namespace ServerTestFramework.Database
{
    /// <summary>
    /// Thrown when trying to access a property for something that doesn't exist.
    /// </summary>
    public class RowDoesNotExistException: ServerTestFramework.UnexpectedTestResultException
    {
        public RowDoesNotExistException(string message): base(message)
        {
        }

        public RowDoesNotExistException(string table, string keys, string keyValues): base("Row does not exist.  Table="+table+(keys==null?"":" using columns "+keys)+(keyValues==null?"":" with values "+keyValues))
        {
        }
    }

    /// <summary>
    /// Common code for all the db *Editor classes.
    /// </summary>
    abstract public class EditorCommon
    {
        /// <summary>
        /// Whether or not the object exists in the db.
        /// If this property is cached, it must use the name "exists".
        /// </summary>
        public abstract bool Exists
        {
            get;
        }

        /// <summary>
        /// If true, then lookups will store their result in a cache, so that subsequent lookups do not hit the DB.
        /// If false, every lookup will hit the DB every time.
        /// </summary>
        public bool UseCaching;

        /// <summary>
        /// This can be enabled for a short time during bulk data editing to turn caching on by default for new instances.  Please leave it off normally unless you have a really good reason.
        /// </summary>
        public static bool EnableCachingByDefaultForNewInstances=false;

        /// <summary>
        /// Clears all locally cached data.
        /// </summary>
        public void ClearCache()
        {
            if (cache!=null)
            {
                cache.Clear();
            }
        }

        //stores the locally cached data
        protected System.Collections.Specialized.HybridDictionary cache=null;

        //adds a piece of data to the local cached store for the object
        protected void SetCacheEntry(string name, object value)
        {
            if (UseCaching && (name=="exists" || Exists))
            {
                if (cache==null)
                {
                    cache=new System.Collections.Specialized.HybridDictionary();
                }

                if (!cache.Contains(name))
                {
                    cache.Add(name, value);
                }
                else
                {
                    cache[name]=value;
                }
            }
        }

        //returns whether we already have a specific piece of cached data
        protected bool HasCachedEntry(string name)
        {
            if (!UseCaching)
            {
                return false;
            }

            if (cache==null)
            {
                return false;
            }

            return cache.Contains(name);
        }

        //utils
        protected static string EscapeString(string str)
        {
            return str.Replace("'","''");
        }

        public EditorCommon()
        {
            UseCaching=EnableCachingByDefaultForNewInstances;
        }
    };
}
