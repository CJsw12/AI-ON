#if !UNITY_WEBGL || UNITY_EDITOR
using System;
using System.Threading.Tasks;
using Unity.InferenceEngine;

namespace UnitEye
{
    /// <summary>Keep an exact-sized CPU copy even when the next camera frame arrives late.</summary>
    public static class GazeOutputReadback
    {
        public static async Task<float[]> CopyAsync(Tensor<float> tensor)
        {
            try
            {
                // A polled ReadbackRequest is only readable for one render frame. The camera and
                // ensemble may be slower; clone in the completion continuation, not on the next tick.
                // The CPU clone also slices pooled GPU buffers to the actual tensor shape.
                using (var copy = await tensor.ReadbackAndCloneAsync())
                    return copy.DownloadToArray();
            }
            catch (ObjectDisposedException) { return null; } // provider stopped during readback
            catch (InvalidOperationException) { return null; } // reject failed GPU transfer; retry next frame
        }
    }
}
#endif
