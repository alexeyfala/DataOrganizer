#:package System.CommandLine

// Late-bound COM goes through reflection, which the Native AOT analysis flags (IL2026, IL2072, IL3050).
#:property PublishAot=false

using System.CommandLine;

Argument<FileInfo> msi = new Argument<FileInfo>("msi") { Description = "The .msi to read." }.AcceptExistingOnly();

RootCommand command = [with("Prints the ProductCode of an .msi, which the bundle needs and WiX does not hand it."), msi];

command.SetAction(parseResult => PrintProductCode(parseResult.GetRequiredValue(msi)));

return command.Parse(args).Invoke();

static int PrintProductCode(FileInfo msi)
{
	// Windows Installer exists on Windows only.
	if (!OperatingSystem.IsWindows())
	{
		Console.Error.WriteLine("Windows Installer runs on Windows only.");

		return 1;
	}

	dynamic installer = Activator.CreateInstance(Type.GetTypeFromProgID("WindowsInstaller.Installer", throwOnError: true)!)!;

	// Mode 0 opens the database read-only.
	dynamic database = installer.OpenDatabase(msi.FullName, 0);

	dynamic view = database.OpenView("SELECT `Value` FROM `Property` WHERE `Property` = 'ProductCode'");

	view.Execute();

	dynamic record = view.Fetch() ?? throw new InvalidDataException($"{msi.FullName} has no ProductCode.");

	Console.WriteLine((string)record.StringData[1]);

	return 0;
}
