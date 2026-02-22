using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CoaterLib
{
    /// <summary>
    /// Represents a queue sorted by priority.
    /// </summary>
    /// <typeparam name="T">The type of elements in the queue.</typeparam>
    /// <remarks>The implementation is not efficient.</remarks>
    public class PriorityQueue<T> : IEnumerable<T>
    {
        /// <summary>
        /// The internal data structure that stores queue elements.
        /// </summary>
        protected List<T> internalQueue = new List<T>();

        /// <summary>
        /// The comparer used to sort queue elements.
        /// </summary>
        protected IComparer<T> specialComparer = null;

        /// <summary>
        /// Initializes a new instance of the PriorityQueue&lt;T&gt; class.
        /// </summary>
        public PriorityQueue() { }

        /// <summary>
        /// Initializes a new instance of the PriorityQueue&lt;T&gt; class and
        /// uses the specified comparer to sort elements.
        /// </summary>
        /// <param name="comparer">The comparer used to sort queue elements.</param>
        public PriorityQueue(IComparer<T> comparer)
        {
            specialComparer = comparer;
        }

        /// <summary>
        /// Gets the number of elements contained in the PriorityQueue&lt;T&gt;.
        /// </summary>
        public int Count
        {
            get
            {
                return internalQueue.Count;
            }
        }

        /// <summary>
        /// Removes all objects from the PriorityQueue&lt;T&gt;.
        /// </summary>
        public void Clear()
        {
            internalQueue.Clear();
        }

        /// <summary>
        /// Creates a new object that is a copy of current instance.
        /// </summary>
        /// <returns>A new object that is a copy of this instance.</returns>
        public object Clone()
        {
            PriorityQueue<T> newPQ = new PriorityQueue<T>(specialComparer);
            foreach (T item in internalQueue)
            {
                newPQ.Enqueue(item);
            }
            
            return newPQ;
        }

        /// <summary>
        /// Searches for the specified item and returns the zero-based index of the first
        /// occurrence within the entire PriorityQueue&lt;T&gt;.
        /// </summary>
        /// <param name="item">The object to locate in the PriorityQueue&lt;T&gt;.
        /// The value can be <b>null</b> for reference types.</param>
        /// <returns>The zero-based index of the first occurrence of <paramref name="item"/>
        /// within the entire PriorityQueue&lt;T&gt;, <b>-1</b> if not found.</returns>
        public int IndexOf(T item)
        {
            return internalQueue.IndexOf(item);
        }

        /// <summary>
        /// Determines whether an element is in the PriorityQueue&lt;T&gt;.
        /// </summary>
        /// <param name="item">The object to locate in the PriorityQueue&lt;T&gt;.
        /// The value can be <b>null</b> for reference types.</param>
        /// <returns><b>true</b> if <paramref name="item"/> is found in the PriorityQueue&lt;T&gt;
        /// ; otherwise, <b>false</b>.</returns>
        public bool Contains(T item)
        {
            return internalQueue.Contains(item);
        }

        /// <summary>
        /// Searches the entire sorted PriorityQueue&lt;T&gt; for an element and returns the
        /// zero-based index of the element.
        /// </summary>
        /// <param name="item">The object to locate. The value can be <b>null</b>
        /// for reference types.</param>
        /// <returns>The zero-based index of <paramref name="item"/> in the sorted PriorityQueue&lt;T&gt;
        /// if found; otherwise, a negative number that is the bitwise complement of
        /// the index of the next element that is larger than <paramref name="item"/> or, if there
        /// is no larger element, the bitwise complement of <b>Count</b>.</returns>
        public int BinarySearch(T item)
        {
            if (specialComparer == null)
            {
                return internalQueue.BinarySearch(item);
            }
            else
            {
                return internalQueue.BinarySearch(item, specialComparer);
            }
        }

        /// <summary>
        /// Copies the entire PriorityQueue&lt;T&gt; to a compatible one-dimensional array,
        /// starting at the specified index of the target array.
        /// </summary>
        /// <param name="array">The one-dimensional array that is the destination of the
        /// elements copied from PriorityQueue&lt;T&gt;. The array must have zero-based
        /// indexing.</param>
        /// <param name="index">The zero-based index in <paramref name="array"/> at which
        /// copying begins.</param>
        public void CopyTo(T[] array, int index)
        {
            internalQueue.CopyTo(array, index);
        }

        /// <summary>
        /// Copies the elements of the PriorityQueue&lt;T&gt; to a new array.
        /// </summary>
        /// <returns>An array containing copies of the elements of the PriorityQueue&lt;T&gt;.</returns>
        public T[] ToArray()
        {
            return internalQueue.ToArray();
        }

        /// <summary>
        /// Adds an object to the PriorityQueue&lt;T&gt;.
        /// </summary>
        /// <param name="item">The object to add to the PriorityQueue&lt;T&gt;.
        /// The value can be <b>null</b> for reference types.</param>
        public void Enqueue(T item)
        {
            internalQueue.Add(item);
            //if (specialComparer == null)
            //{
            //    internalQueue.Sort();
            //}
            //else
            //{
            //    internalQueue.Sort(specialComparer);
            //}
        }

        /// <summary>
        /// Removes and returns the object at the beginning of the PriorityQueue&lt;T&gt;.
        /// </summary>
        /// <returns>The object that is removed from the beginning of the PriorityQueue&lt;T&gt;.</returns>
        public T Dequeue()
        {
            T item = internalQueue[0];
            internalQueue.RemoveAt(0);

            return item;
        }

        /// <summary>
        /// Returns the object at the beginning of the PriorityQueue&lt;T&gt; without
        /// removing it.
        /// </summary>
        /// <returns>The object at the beginning of PriorityQueue&lt;T&gt;.</returns>
        public T Peek()
        {
            return internalQueue[0];
        }

        /// <summary>
        /// Returns an enumerator that iterates through the PriorityQueue&lt;T&gt;.
        /// </summary>
        /// <returns>An enumerator for the PriorityQueue&lt;T&gt;.</returns>
        public IEnumerator<T> GetEnumerator()
        {
            return internalQueue.GetEnumerator();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return ((System.Collections.IEnumerable)internalQueue).GetEnumerator();
        }
    }
}
