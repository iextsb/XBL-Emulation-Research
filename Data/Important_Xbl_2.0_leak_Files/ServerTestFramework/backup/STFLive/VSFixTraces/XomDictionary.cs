using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;

namespace STF.common.mgmt
{
    [ComVisible(false)]
    public class XomDictionary<TObject>
    {
        // IMPORTANT NOTE:
        //
        // This file follows this pattern when accessing _ObjectsByName:
        //
        // READ operations:
        //   1. Get local reference to _ObjectsByName
        //   2. Do read operation
        //
        // Note: if read operation requires a single reference to _ObjectsByName, there is 
        // no need to get a local reference.
        //
        // WRITE operations:
        //   1. Get local reference to _ObjectsByName
        //   2. Perform a copy of it
        //   3. Do write operation
        //   4. Assign _ObjectsByName to local reference
        //

        private volatile Dictionary<string, TObject>  _ObjectsByName;
        private object                                _WriterLock;

        public XomDictionary()
        {
            _ObjectsByName = new Dictionary<string, TObject>(StringComparer.InvariantCultureIgnoreCase);
            _WriterLock = new object();
        }

        public TObject this[string key]
        {
            get
            {
                // We're changing the expected behavior -- this will return null if the 
                // key does not exist. Dictionary would throw an exception, but the 
                // xmgmt code seems to expect a null.

                TObject obj;
                if (!_ObjectsByName.TryGetValue(key, out obj))
                {
                    obj = default(TObject);
                }
                return obj;
            }

            set
            {
                Add(key, value);
            }
        }

        public int Count
        {
            get { return _ObjectsByName.Count; }
        }

        public bool ContainsKey(string name)
        {
            return _ObjectsByName.ContainsKey(name);
        }

        public bool TryGetValue(string name, out TObject obj)
        {
            return _ObjectsByName.TryGetValue(name, out obj);
        }

        public void Add(string name, TObject obj)
        {
            // This is expected to be an infrequent operation. Every add requires O(n 
            // log n) time since we have to copy the existing dictionary and "re-sort" 
            // it.
            Dictionary<string, TObject> objects, newObjects;
            lock (_WriterLock)
            {
                objects = _ObjectsByName;

                newObjects = new Dictionary<string, TObject>(
                    _ObjectsByName, 
                    StringComparer.InvariantCultureIgnoreCase);
                newObjects[name] = obj;

                // plunk it back in
                _ObjectsByName = newObjects;
            }
        }

        public bool Remove(string name)
        {
            Dictionary<string, TObject> objects, newObjects;
            lock (_WriterLock)
            {
                objects = _ObjectsByName;
                
                // Shortcut - if object isn't in dictionary, bail out
                if (!objects.ContainsKey(name))
                {
                    return false;
                }

                newObjects = new Dictionary<string, TObject>(
                    objects, 
                    StringComparer.InvariantCultureIgnoreCase);
                bool ret = newObjects.Remove(name);

                // plunk it back in
                _ObjectsByName = newObjects;

                return ret;
            }
        }

        public void ForEach(Action<TObject> action)
        {
            // Must get local reference
            Dictionary<string, TObject> objects = _ObjectsByName;
            foreach (TObject obj in objects.Values)
            {
                action(obj);
            }
        }

        public void SortedForEach(Action<TObject> action)
        {
            // Must get local reference
            Dictionary<string, TObject> objects = _ObjectsByName;
            var sortedKeys = objects
                .Select(d => d.Key)
                .OrderBy(d => d, StringComparer.InvariantCultureIgnoreCase);

            foreach (string key in sortedKeys)
            {
                TObject obj = objects[key];
                // obj can't be null since the dictionary can't change from under us
                action(obj);
            }
        }

    }

}
