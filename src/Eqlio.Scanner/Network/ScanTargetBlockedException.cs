namespace Eqlio.Scanner.Network;

/// <summary>The page, or a page it redirected to, is on an address the scanner may not contact.</summary>
public sealed class ScanTargetBlockedException(string message) : Exception(message);
