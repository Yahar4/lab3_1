using Lab3;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Reflection.Metadata;
using System.Text;

public static class PeerServer
{
    private static TcpListener listener;
    public static int Port { get; set; }

    public static void Start()
    {
        listener = new TcpListener(IPAddress.Any, 0);
        listener.Start();
        Port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var thread = new Thread(AcceptLoop) { IsBackground = true };
        thread.Start();
    }

    private static void AcceptLoop()
    {
        while (true)
        {
            try
            {
                TcpClient client = listener.AcceptTcpClient();
                Task.Run(() => Handle(client));
            }
            catch { break; }
        }
    }

    private static void Handle(TcpClient client)
    {
        try
        {
            using(client)
            {
                var stream = client.GetStream();
                var reader = new StreamReader(stream, Encoding.UTF8);
                var writer = new StreamWriter(stream, Encoding.UTF8);

                string[] p = (reader.ReadLine() ?? "").Split("\t");

                if (p[0] != "GET" || p.Length < 2)
                {
                    return;
                }

                List<Car> cars = Loader.GetCached(p[1]);
                if (cars is null)
                {
                    writer.WriteLine("NONE");
                    return;
                }

                writer.WriteLine(cars.Count);
                foreach (Car car in cars)
                {
                    writer.WriteLine(CarText.ToLine(car));
                }
            }
        } catch { }
    }
}
