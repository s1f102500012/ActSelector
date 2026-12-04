using System;
using System.Linq;
using System.Reflection;
using Godot;

internal static class ActSelectorBridge
{
	private const string ApiType = "ActSelector.ActSelectorApi";

	private static Type? _api;

	public static void Declare(string json, string? imageBaseDir)
	{
		if (!TryDeclare(json, imageBaseDir))
		{
			Callable.From(() => { TryDeclare(json, imageBaseDir); }).CallDeferred();
		}
	}

	public static bool? IsEnabled(string actId) =>
		Find("IsEnabled", typeof(string))?.Invoke(null, new object[] { actId }) as bool?;

	private static bool TryDeclare(string json, string? imageBaseDir) =>
		Find("Declare", typeof(string), typeof(string)) is { } declare
		&& declare.Invoke(null, new object?[] { json, imageBaseDir }) is int;

	private static MethodInfo? Find(string name, params Type[] parameters)
	{
		_api ??= AppDomain.CurrentDomain.GetAssemblies()
			.Select(assembly => assembly.GetType(ApiType, throwOnError: false))
			.FirstOrDefault(type => type != null);
		return _api?.GetMethod(name, BindingFlags.Public | BindingFlags.Static, null, parameters, null);
	}
}
