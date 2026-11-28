using System;
using System.Collections.Generic;

public static class ServiceLocator 
{
    private static readonly Dictionary<Type, object> services = new();

    public static void Register<T>(T service) => services[typeof(T)] = service;
    public static T Get<T>() => (T)services[typeof(T)];
    public static void Clear() => services.Clear();
}
