using System.ComponentModel;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace CtrlCRepro;

using static NativeMethods;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
	public MainWindow()
	{
		InitializeComponent();
	}

	void DisplayOutput(string text)
	{
		if (!Dispatcher.CheckAccess())
		{
			Dispatcher.Invoke(() => DisplayOutput(text));
			return;
		}

		txtOutput.AppendText(text);
		txtOutput.ScrollToEnd();
	}

	Stream? _stdin;

	private void cmdLaunch_Click(object sender, RoutedEventArgs e)
	{
		string system32 = Environment.GetFolderPath(Environment.SpecialFolder.System);

		ugLaunch.IsEnabled = false;

		var cmdLaunch = (Button)sender;

		string config = cmdLaunch.Tag.ToString() ?? "CN";

		string programFile;
		string arguments;
		ProcessCreationFlags additionalFlags;

		switch (config[0])
		{
			case 'C':
				programFile = Path.Combine(system32, "cmd.exe");
				arguments = "";
				break;
			case 'P':
				programFile = Path.Combine(system32, "ping.exe");
				arguments = "-n 8 127.0.0.1";
				break;
			default:
				return;
		}

		arguments = Path.GetFileName(programFile) + " " + arguments;

		additionalFlags = 0;

		if (config[1] == 'N')
			additionalFlags |= ProcessCreationFlags.NewProcessGroup;

		Task.Run(
			() =>
			{
				LaunchProcessInPseudoConsole(
					programFile,
					arguments,
					additionalFlags,
					stdin => _stdin = stdin);
			}).ContinueWith(
			_ =>
			{
				ugLaunch.IsEnabled = true;
				_stdin = null;
			},
			TaskScheduler.FromCurrentSynchronizationContext());
	}

	private void cmdInjectExit_Click(object sender, RoutedEventArgs e)
	{
		_stdin?.Write(Encoding.ASCII.GetBytes("exit"));
	}

	private void cmdInjectEnter_Click(object sender, RoutedEventArgs e)
	{
		_stdin?.WriteByte(13);
	}

	private void cmdCtrlC_Click(object sender, RoutedEventArgs e)
	{
		_stdin?.WriteByte(3);
	}

	void LaunchProcessInPseudoConsole(string fileName, string arguments, ProcessCreationFlags additionalFlags, Action<Stream> stdinReady)
	{
		var size =
			new COORD()
			{
				X = 80,
				Y = 25,
			};

		using (var stdinPipe = new AnonymousPipeServerStream(PipeDirection.Out, HandleInheritability.Inheritable))
		using (var stdoutPipe = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable))
		{
			var stdinReadSide = stdinPipe.ClientSafePipeHandle;
			var stdoutWriteSide = stdoutPipe.ClientSafePipeHandle;

			int hResult = CreatePseudoConsole(
				size,
				stdinReadSide,
				stdoutWriteSide,
				dwFlags: 0,
				out var hPC);

			if (hResult != 0)
				throw new Win32Exception(hResult);

			try
			{
				stdinReadSide.Close();
				stdoutWriteSide.Close();

				var startupInfo = new STARTUPINFOEX();

				startupInfo.StartupInfo.dwXCountChars = size.X;
				startupInfo.StartupInfo.dwYCountChars = size.Y;
				startupInfo.StartupInfo.dwFillAttribute = ConsoleAttributes.ForegroundWhite | ConsoleAttributes.BackgroundBlack;
				startupInfo.StartupInfo.dwFlags =
					StartFlags.UseCountChars |
					StartFlags.UseFillAttribute;

				int attributeListSize = 0;

				bool success = InitializeProcThreadAttributeList(
					IntPtr.Zero,
					dwAttributeCount: 1,
					dwFlags_ReservedZero: 0,
					ref attributeListSize);

				if (success || (Marshal.GetLastWin32Error() != ERROR_INSUFFICIENT_BUFFER))
					throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to calculate proc thread attribute list structure size");

				using (var attributeListBuffer = new GlobalHeapMemoryAllocation(attributeListSize))
				using (var pseudoConsoleHandleBuffer = new GlobalHeapMemoryAllocation(IntPtr.Size))
				{
					success = InitializeProcThreadAttributeList(
						attributeListBuffer,
						dwAttributeCount: 1,
						dwFlags_ReservedZero: 0,
						ref attributeListSize);

					if (!success)
						throw new Win32Exception();

					try
					{
						startupInfo.lpAttributeList = attributeListBuffer;

						Marshal.WriteIntPtr(pseudoConsoleHandleBuffer, 0, hPC);

						success = UpdateProcThreadAttribute(
							startupInfo.lpAttributeList,
							dwFlags_ReservedZero: 0,
							ProcThreadAttributeMacroValue.PROC_THREAD_ATTRIBUTE_PSEUDOCONSOLE,
							hPC,
							(UIntPtr)IntPtr.Size,
							lpPreviousValue_ReservedZero: IntPtr.Zero,
							lpReturnSize_ReservedZero: IntPtr.Zero);

						if (!success)
							throw new Win32Exception();

						char[] argumentsBuffer = new char[arguments.Length + 1];

						arguments.CopyTo(argumentsBuffer);

						var processSecurityAttributes = new SECURITY_ATTRIBUTES();
						var threadSecurityAttributes = new SECURITY_ATTRIBUTES();

						var processInformation = new PROCESS_INFORMATION();

						success = CreateProcessW(
							fileName,
							argumentsBuffer,
							lpProcessAttributes: ref processSecurityAttributes,
							lpThreadAttributes: ref threadSecurityAttributes,
							bInheritHandles: false,
							additionalFlags |
							ProcessCreationFlags.DefaultErrorMode |
							ProcessCreationFlags.ExtendedStartupInfoPresent |
							ProcessCreationFlags.InheritParentAffinity,
							lpEnvironment: IntPtr.Zero, // copy this process'
							lpCurrentDirectory: null, // use this process'
							ref startupInfo,
							ref processInformation);

						if (!success)
							throw new Win32Exception();

						try
						{
							stdinReady(stdinPipe);

							var cancellationTokenSource = new CancellationTokenSource();

							var cancellationToken = cancellationTokenSource.Token;

							var outputTask = CreateOutputTask(stdoutPipe);

							new ProcessWaitHandle(processInformation.hProcess).WaitOne();

							ClosePseudoConsole(hPC);
							hPC = IntPtr.Zero;

							outputTask.Wait();

							DisplayOutput("[[TERMINATED]]\n\n");

							cancellationTokenSource.Cancel();
						}
						finally
						{
							CloseHandle(processInformation.hProcess);
							CloseHandle(processInformation.hThread);
						}
					}
					finally
					{
						DeleteProcThreadAttributeList(attributeListBuffer);
					}
				}
			}
			finally
			{
				if (hPC != IntPtr.Zero)
					ClosePseudoConsole(hPC);
			}
		}
	}

	private Task CreateOutputTask(AnonymousPipeServerStream stdoutPipe)
	{
		void PumpOutput()
		{
			while (true)
			{
				int ch = stdoutPipe.ReadByte();

				if (ch < 0)
					break;

				string text;

				if (ch == 13)
					text = "\n";
				else if (ch == 10)
					continue;
				else if (ch < 32)
					text = "^" + "@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_"[ch];
				else
					text = ((char)ch).ToString();

				DisplayOutput(text);
			}

			DisplayOutput("[[END OF OUTPUT]]");
		}

		return Task.Run(PumpOutput);
	}
}
