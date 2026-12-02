$ErrorActionPreference = 'Stop'
$path = "$PSScriptRoot/../Packages/de.uniulm.uniteye/Scripts/Runtime/Utility/GazeOutputReadback.cs"
if (!(Test-Path $path)) { throw 'Missing durable gaze output readback.' }
$stub = @'
using System;
using System.Threading.Tasks;
using Unity.InferenceEngine;
namespace Unity.InferenceEngine {
 public sealed class Tensor<T> : IDisposable {
  public T[] Values; public bool Disposed;
  public TaskCompletionSource<Tensor<T>> Completion = new TaskCompletionSource<Tensor<T>>();
  public Task<Tensor<T>> ReadbackAndCloneAsync() { return Completion.Task; }
  public T[] DownloadToArray() { return (T[])Values.Clone(); }
  public void Dispose() { Disposed = true; }
 }
}
'@
$source = Get-Content $path -Raw
Add-Type -TypeDefinition ($stub + "`n" + ($source -replace '(?m)^using .+;\r?\n',''))
$tensor = New-Object 'Unity.InferenceEngine.Tensor[float]'
$read = [UnitEye.GazeOutputReadback]::CopyAsync($tensor)
if ($read.IsCompleted) { throw 'Pending GPU result must not publish early.' }
$copy = New-Object 'Unity.InferenceEngine.Tensor[float]'
$copy.Values = [float[]]@(1,2,3)
$tensor.Completion.SetResult($copy)
if (!$read.Wait(3000)) { throw 'Readback did not finish.' }
if ($read.Result.Length -ne 3 -or $read.Result[2] -ne 3) { throw 'Tensor values were truncated or padded.' }
if (!$copy.Disposed) { throw 'CPU clone leaked.' }
$copy.Values[0] = 99
if ($read.Result[0] -ne 1) { throw 'Published result must outlive its source.' }
$broken = New-Object 'Unity.InferenceEngine.Tensor[float]'
$retry = [UnitEye.GazeOutputReadback]::CopyAsync($broken)
$broken.Completion.SetException((New-Object InvalidOperationException 'expired readback'))
if (!$retry.Wait(3000) -or $null -ne $retry.Result) { throw 'Failed readback must be rejected so the next frame can retry.' }
Write-Output 'PASS durable readback: pending, exact shape, independent copy, disposal, failed-frame rejection.'
