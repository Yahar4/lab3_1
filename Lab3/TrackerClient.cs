using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;

public static class TrackerClient 
{
    public static string Host = "127.0.0.1";
    public static int Port = 5000;
    public static string LastError = "";

    public static TcpClient Connect(string host, int port)
    {
        var client = new TcpClient();
        if (!client.ConnectAsync(host, port).Wait(5000)) 
        {
            client.Close();
            throw new TimeoutException();
        }

        client.ReceiveTimeout = 6000;
        return client;
    }

    private static string Request(string line)
    {
        try
        {
            using(var client = Connect(Host, Port))
            {
                var stream = client.GetStream();
                var writer = new StreamWriter(stream, Encoding.UTF8);
                var reader = new StreamReader(stream, Encoding.UTF8);

                writer.WriteLine(line);
                LastError = "";
                return reader.ReadLine();
            }
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return null;
        }
    }

    public static void Announce(string key)
    {
        Request($"ANNOUNCE\t{PeerServer.Port}\t{key}");
    }
    public static void Bye()
    {
        Request($"BYE\t{PeerServer.Port}");
    }
    public static void Dead(string endpoint)
    {
        Request($"DEAD\t{endpoint}");
    }

    public static List<string> GetPeers(string key)
    {
        string reply = Request($"GET\t{PeerServer.Port}\t{key}");

        if (string.IsNullOrEmpty(reply))
        {
            return new List<string>();
        }

        return reply.Split(";", StringSplitOptions.RemoveEmptyEntries).ToList();
    }
}

