using Microsoft.Win32.SafeHandles;

namespace CtrlCRepro;

class ProcessWaitHandle : WaitHandle
{
	public ProcessWaitHandle(IntPtr hProcess)
	{
		SafeWaitHandle = new SafeWaitHandle(hProcess, ownsHandle: false);
	}
}
