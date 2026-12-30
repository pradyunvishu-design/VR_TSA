using System;
using System.Collections;

namespace First180.Practice.Editor
{
    // EditorApplication.update only calls MoveNext. Unlike StartCoroutine it
    // does not automatically run the iterator returned by "yield return".
    internal static class VerificationSteps
    {
        // Accept nested checks and single-frame waits only. A future coroutine
        // using another instruction must supply a real adapter, never skip it.
        internal static IEnumerator Frames(IEnumerator steps, int depth=0)
        {
            if (steps==null) throw new ArgumentNullException(nameof(steps));
            if (depth>32) throw new InvalidOperationException("Recursive verification step");
            try
            {
                while (steps.MoveNext())
                {
                    object current=steps.Current;
                    if (current==null) { yield return null; continue; }
                    if (current is not IEnumerator nested)
                        throw new InvalidOperationException("Unsupported Editor wait "+current.GetType().Name);
                    IEnumerator child=Frames(nested,depth+1);
                    try
                    {
                        while (child.MoveNext()) yield return null;
                    }
                    finally { (child as IDisposable)?.Dispose(); }
                }
            }
            finally { (steps as IDisposable)?.Dispose(); }
        }
    }
}
