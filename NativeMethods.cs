using System.Runtime.InteropServices;

using Microsoft.Win32.SafeHandles;

namespace CtrlCRepro;

static class NativeMethods
{
	[DllImport("kernel32", SetLastError = false)]
	public static extern int CreatePseudoConsole(COORD size, SafePipeHandle hInput, SafePipeHandle hOutput, int dwFlags, out IntPtr phPC);
	[DllImport("kernel32")]
	public static extern void ClosePseudoConsole(IntPtr hPC);
	[DllImport("kernel32", SetLastError = true)]
	public static extern bool InitializeProcThreadAttributeList(IntPtr lpAttributeList, int dwAttributeCount, int dwFlags_ReservedZero, ref int lpSize);
	[DllImport("kernel32", SetLastError = true)]
	public static extern bool UpdateProcThreadAttribute(IntPtr lpAttributeList, int dwFlags_ReservedZero, UIntPtr Attribute, IntPtr lpValue, UIntPtr cbSize, IntPtr lpPreviousValue_ReservedZero, IntPtr lpReturnSize_ReservedZero);
	[DllImport("kernel32")]
	public static extern void DeleteProcThreadAttributeList(IntPtr lpAttributeList);
	[DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
	public static extern bool CreateProcessW(string? lpApplicationName, char[] lpCommandLine, ref SECURITY_ATTRIBUTES lpProcessAttributes, ref SECURITY_ATTRIBUTES lpThreadAttributes, bool bInheritHandles, ProcessCreationFlags dwCreationFlags, IntPtr lpEnvironment, string? lpCurrentDirectory, ref STARTUPINFOEX lpStartupInfo, ref PROCESS_INFORMATION lpProcessInformation);
	[DllImport("kernel32", SetLastError = true)]
	public static extern bool GenerateConsoleCtrlEvent(ConsoleCtrlEvent dwCtrlEvent, int dwProcessGroupId);
	[DllImport("kernel32", SetLastError = true)]
	public static extern bool AttachConsole(int dwProcessId);
	[DllImport("kernel32", SetLastError = true)]
	public static extern IntPtr GetStdHandle(StandardHandles nStdHandle);
	[DllImport("kernel32", SetLastError = true)]
	public static extern bool FreeConsole();
	[DllImport("kernel32", SetLastError = true)]
	public static extern void CloseHandle(IntPtr hObject);

	[StructLayout(LayoutKind.Sequential)]
	public struct COORD
	{
		public short X; // Column (horizontal)
		public short Y; // Row (vertical)
	}

	public const int ERROR_INSUFFICIENT_BUFFER = 122;

	[StructLayout(LayoutKind.Sequential)]
	public struct STARTUPINFO
	{
		public static readonly int Size = Marshal.SizeOf<STARTUPINFO>();

		public int cb;
		public readonly string? lpReserved = null;
		public string? lpDesktop;
		public string? lpTitle;
		public int dwX;
		public int dwY;
		public int dwXSize;
		public int dwYSize;
		public int dwXCountChars;
		public int dwYCountChars;
		public ConsoleAttributes dwFillAttribute;
		public StartFlags dwFlags;
		public short wShowWindow;
		public readonly short cbReserved2;
		public readonly IntPtr lpReserved2;
		public IntPtr hStdInput;
		public IntPtr hStdOutput;
		public IntPtr hStdError;

		public STARTUPINFO()
		{
			cb = Size;
		}
	}

	[Flags]
	public enum ConsoleAttributes : int
	{
		ForegroundBlack = 0x00,
		ForegroundBlue = 0x01,
		ForegroundGreen = 0x02,
		ForegroundRed = 0x04,
		ForegroundIntensity = 0x08,

		ForegroundCyan = ForegroundBlue | ForegroundGreen,
		ForegroundYellow = ForegroundRed | ForegroundGreen,
		ForegroundMagenta = ForegroundRed | ForegroundBlue,
		ForegroundWhite = ForegroundBlue | ForegroundGreen | ForegroundRed,

		BackgroundBlack = 0x00,
		BackgroundBlue = 0x10,
		BackgroundGreen = 0x20,
		BackgroundRed = 0x40,
		BackgroundIntensity = 0x80,

		BackgroundCyan = BackgroundBlue | BackgroundGreen,
		BackgroundYellow = BackgroundRed | BackgroundGreen,
		BackgroundMagenta = BackgroundRed | BackgroundBlue,
		BackgroundWhite = BackgroundBlue | BackgroundGreen | BackgroundRed,
	}

	[Flags]
	public enum StartFlags : int
	{
		UseShowWindow = 0x0001,
		UseSize = 0x0002,
		UsePosition = 0x0004,
		UseCountChars = 0x0008,
		UseFillAttribute = 0x0010,
		RunFullScreen = 0x0020,
		ForceOnFeedback = 0x0040,
		ForceOffFeedback = 0x0080,
		UseStdHandles = 0x0100,
		UseHotKey = 0x0200,
		TitleIsLinkName = 0x0800,
		TitleIsAppID = 0x1000,
		PreventPinning = 0x2000,
		UntrustedSource = 0x8000,
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct STARTUPINFOEX
	{
		public static readonly int ExtendedSize = Marshal.SizeOf<STARTUPINFOEX>();

		public STARTUPINFO StartupInfo;
		public IntPtr lpAttributeList;

		public STARTUPINFOEX()
		{
			StartupInfo.cb = ExtendedSize;
		}
	}

	public class ProcThreadAttributeMacroValue
	{
		public const UIntPtr PROC_THREAD_ATTRIBUTE_PARENT_PROCESS = 0x00020000;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_HANDLE_LIST = 0x00020002;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_GROUP_AFFINITY = 0x00030003;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_PREFERRED_NODE = 0x00020004;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_IDEAL_PROCESSOR = 0x00030005;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_UMS_THREAD = 0x00030006;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_MITIGATION_POLICY = 0x00020007;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_SECURITY_CAPABILITIES = 0x00020009;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_PROTECTION_LEVEL = 0x0002000B;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_PSEUDOCONSOLE = 0x00020016;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_MACHINE_TYPE = 0x00020019;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_ENABLE_OPTIONAL_XSTATE_FEATURES = 0x0003001B;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_SVE_VECTOR_LENGTH = 0x0002001E;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_JOB_LIST = 0x0002000D;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_CHILD_PROCESS_POLICY = 0x0002000E;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_ALL_APPLICATION_PACKAGES_POLICY = 0x0002000F;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_WIN32K_FILTER = 0x00020010;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_DESKTOP_APP_POLICY = 0x00020012;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_MITIGATION_AUDIT_POLICY = 0x00020018;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_COMPONENT_FILTER = 0x0002001A;
		public const UIntPtr PROC_THREAD_ATTRIBUTE_TRUSTED_APP = 0x0002001D;
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct SECURITY_ATTRIBUTES
	{
		public int nLength;
		public IntPtr lpSecurityDescriptor;
		public int bInheritHandle;
	}

	public enum ProcessCreationFlags
	{
		DebugProcess = 0x00000001,
		DebugOnlyThisProcess = 0x00000002,
		Suspended = 0x00000004,
		DetachedProcess = 0x00000008,
		NewConsole = 0x00000010,
		NewProcessGroup = 0x00000200,
		UnicodeEnvironment = 0x00000400,
		SeparateWOWVDM = 0x00000800,
		SharedWOWVDM = 0x00001000,
		InheritParentAffinity = 0x00010000,
		ProtectedProcess = 0x00040000,
		ExtendedStartupInfoPresent = 0x00080000,
		SecureProcess = 0x00400000,
		BreakAwayFromJob = 0x01000000,
		PreserveCodeAuthorizationLevel = 0x02000000,
		DefaultErrorMode = 0x04000000,
		NoWindow = 0x08000000,
	}

	[StructLayout(LayoutKind.Sequential)]
	public struct PROCESS_INFORMATION
	{
		public IntPtr hProcess;
		public IntPtr hThread;
		public int dwProcessId;
		public int dwThreadId;
	}

	public enum ConsoleCtrlEvent
	{
		ControlCEvent = 0,
		ControlBreakEvent = 1,
	}

	public enum StandardHandles
	{
		STD_INPUT_HANDLE = -10,
		STD_OUTPUT_HANDLE = -11,
		STD_ERROR_HANDLE = -12,
	}
}
