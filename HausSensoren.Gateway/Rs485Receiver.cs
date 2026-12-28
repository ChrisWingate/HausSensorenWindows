using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Text;

namespace HausSensoren.Gateway;

public class Rs485Receiver : IDisposable
{
    private readonly SerialPort _port = new(
        Environment.GetEnvironmentVariable("HAUSSENSOREN_COM_PORT") ?? "COM7",
        9600)
    {
        ReadTimeout = 1000,
        Encoding = Encoding.UTF8,
    };

    public void Start()
    {
        _port.Open();
    }

    public string? Read()
    {
        try
        {
            return _port.ReadLine().Trim();
        }
        catch (TimeoutException)
        {
            return null;
        }
    }

    public void Send(string message)
    {
        _port.WriteLine(message);
    }

    public void Dispose()
    {
        _port.Dispose();
    }
}
