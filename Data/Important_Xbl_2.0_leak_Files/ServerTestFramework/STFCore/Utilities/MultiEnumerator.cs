using System;
using System.Collections;
using System.Collections.Generic;

namespace ServerTestFramework.Utilities
{
    /// <summary>
    /// An enumerator for enumerating over multiple enumerators simultaneously.
    /// </summary>
    /// <typeparam name="T">The type of values over which the base enumerators enumerate.</typeparam>
    public class MultiEnumerator<T> : IEnumerable<List<MultiEnumerator<T>.Entry>>
    {
        /// <summary>
        /// A single value from an enumerable.
        /// </summary>
        public class Entry
        {
            /// <summary>The value from the enumerable.</summary>
            public T Value { get; set; }
            /// <summary>If true, the Value is valid. If false, it is not.</summary>
            public bool Valid { get; set; }
        }

        /// <summary>
        /// The Enumerator for a MultiEnumerator.
        /// </summary>
        public class Enumerator : IEnumerator<List<Entry>>
        {
            /// <summary>The enumerators to enumerate over.</summary>
            protected IEnumerable<IEnumerator<T>> Enumerators;

            /// <summary>The current value of the enumerator.</summary>
            protected List<Entry> CurrentValue;

            /// <summary>
            /// Creates an Enumerator for the given enumerables.
            /// </summary>
            /// <param name="enumerables">The enumerables to enumerate over.</param>
            internal Enumerator (IEnumerable<IEnumerable<T>> enumerables)
            {
                List<IEnumerator<T>> enums = new List<IEnumerator<T>>();

                foreach (IEnumerable<T> enumerable in enumerables)
                {
                    enums.Add(enumerable.GetEnumerator());
                }

                Enumerators = enums;
            }

            /// <summary>
            /// Disposes the enumerator.
            /// </summary>
            public void Dispose ()
            {
                foreach (IEnumerator<T> enm in Enumerators)
                {
                    enm.Dispose();
                }
                Enumerators = null;
                CurrentValue = null;
            }

            /// <summary>
            /// Moves the enumerator to the next value.
            /// </summary>
            /// <returns>True if there is a value; false if the end of the list has been reached.</returns>
            public bool MoveNext ()
            {
                bool ans = false;
                List<Entry> newCurrent = new List<Entry>();

                foreach (IEnumerator<T> enm in Enumerators)
                {
                    bool hasOne = enm.MoveNext();
                    ans = ans || hasOne;

                    newCurrent.Add(new Entry()
                    {
                        Value = (hasOne ? enm.Current : default(T)),
                        Valid = hasOne
                    });
                }

                CurrentValue = newCurrent;
                return ans;
            }

            /// <summary>
            /// Resets the enumerator to its initial state.
            /// </summary>
            public void Reset ()
            {
                foreach (IEnumerator<T> enm in Enumerators)
                {
                    enm.Reset();
                }
            }

            /// <summary>
            /// The current value of the enumerator.
            /// </summary>
            public List<Entry> Current
            {
                get
                {
                    return CurrentValue;
                }
            }

            /// <summary>
            /// The current value of the enumerator.
            /// </summary>
            object IEnumerator.Current
            {
                get
                {
                    return CurrentValue;
                }
            }
        }

        /// <summary>Our Enumerables.</summary>
        protected IEnumerable<IEnumerable<T>> Enumerables;

        /// <summary>
        /// Creates a MultiEnumerator from the given IEnumerables.
        /// </summary>
        /// <param name="enumerables">The IEnumerables to enumerate.</param>
        public MultiEnumerator (params IEnumerable<T>[] enumerables)
        {
            Enumerables = new List<IEnumerable<T>>(enumerables);
        }

        /// <summary>
        /// Creates a MultiEnumerator from the given IEnumerables.
        /// </summary>
        /// <param name="enumerables">The IEnumerables to enumerate.</param>
        public MultiEnumerator (IEnumerable<IEnumerable<T>> enumerables)
        {
            Enumerables = new List<IEnumerable<T>>(enumerables);
        }

        /// <summary>
        /// Creates an enumerator for this MultiEnumerator.
        /// </summary>
        /// <returns>An enumerator for this MultiEnumerator.</returns>
        public IEnumerator<List<Entry>> GetEnumerator ()
        {
            return new Enumerator(Enumerables);
        }

        /// <summary>
        /// Creates an enumerator for this MultiEnumerator.
        /// </summary>
        /// <returns>An enumerator for this MultiEnumerator.</returns>
        IEnumerator IEnumerable.GetEnumerator ()
        {
            return new Enumerator(Enumerables);
        }
    }
}
