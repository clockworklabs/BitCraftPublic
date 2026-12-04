using System.IO;
using System.Net;
using System.Text;
using UnityEngine;
using System;

public class HttpRequestUtil
{
    [Serializable]
    private class DbDnsSuccess
    {
        public string domain;
        public string address;
    }

    [Serializable]
    private class DbDnsFailure
    {
        public string domain;
    }

    [Serializable]
    private class DbDnsResponse
    {
        public DbDnsSuccess Success;
        public DbDnsFailure Failure;
    }


    private static string BaseUri(string host, string moduleName)
    {
        if (host.ToLower().StartsWith("ws://"))
        {
            host = "http" + host.Remove(0, 2);
        }
        else if (host.ToLower().StartsWith("wss://"))
        {
            host = "https" + host.Remove(0, 3);
        }
        else if (!host.ToLower().StartsWith("http"))
        {
            host = "http://" + host;
        }

        return $"{host}/v1/database/{moduleName}";
    }

    public static string GetDatabaseAddress(string host, string moduleName)
    {
        var uri = $"{BaseUri(host, moduleName)}/identity/";
        var request = WebRequest.Create(uri) as HttpWebRequest;
        request.Timeout = 6000;
        request.Method = "GET";

        // TODO: double check this method is correct, I think the response parsing is broken?

        try
        {
            using (var response = (HttpWebResponse)request.GetResponse())
            {
                if (response.StatusCode != HttpStatusCode.OK)
                {
                    Debug.LogError($"Failed to reach host: {host} and module: {moduleName}. Status code: {response.StatusCode}.");
                    return "";
                }

                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    var responseFromServer = reader.ReadToEnd();
                    var parsed = JsonUtility.FromJson<DbDnsResponse>(responseFromServer);

                    if (!string.IsNullOrEmpty(parsed.Success.address))
                    {
                        return parsed.Success.address;
                    }
                }
            }
        }
        catch (WebException e)
        {
            Debug.LogError($"WebException occurred: {e.Message}");
            return "";
        }
        catch (Exception e)
        {
            Debug.LogError($"Exception occurred: {e.Message}");
            return "";
        }

        Debug.LogError($"Could not find module: {moduleName} for this host: {host}.");
        return "";
    }

    public static bool CallReducer(string host, string moduleName, string reducer, string json, string authToken = null)
    {
        var uri = $"{BaseUri(host, moduleName)}/call/{reducer}";
        if (authToken != null)
        {
            authToken = $"Bearer {authToken}";
        }
        return PostRequest(uri, json, authToken) != null;
    }

    public static string SqlQuery(string host, string moduleName, string query, string authToken = null)
    {
        var uri = $"{BaseUri(host, moduleName)}/sql/";
        if (authToken != null)
        {
            authToken = $"Bearer {authToken}";
        }
        return PostRequest(uri, query, authToken);
    }

    public static string PostRequest(string uri, string requestBody, string authTokenData = null)
    {
        try
        {
            var request = WebRequest.Create(uri) as HttpWebRequest;

            request.Method = "POST";
            request.Timeout = -1;
            request.ContentType = "application/json";
            if (!string.IsNullOrEmpty(authTokenData))
            {
                request.Headers["Authorization"] = authTokenData;
            }

            var byteArray = Encoding.ASCII.GetBytes(requestBody);
            request.ContentLength = byteArray.Length;

            using (var dataStream = request.GetRequestStream())
            {
                dataStream.Write(byteArray, 0, byteArray.Length);
            }

            using (var response = request.GetResponse() as HttpWebResponse)
            {
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    return reader.ReadToEnd();
                }
            }
        }
        catch (WebException ex)
        {
            Debug.LogError($"WebException occurred: {ex.Message}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Exception occurred: {ex.Message}");
        }

        return null;
    }

    public static string MakeRequest(string uri, string requestBody, string authTokenData = null, string method = "POST")
    {
        try
        {
            var request = WebRequest.Create(uri) as HttpWebRequest;

            request.Method = method;
            request.Timeout = -1;
            request.ContentType = "application/json";
            if (!string.IsNullOrEmpty(authTokenData))
            {
                request.Headers["Authorization"] = authTokenData;
            }

            var byteArray = Encoding.ASCII.GetBytes(requestBody);
            request.ContentLength = byteArray.Length;

            using (var dataStream = request.GetRequestStream())
            {
                dataStream.Write(byteArray, 0, byteArray.Length);
            }

            using (var response = request.GetResponse() as HttpWebResponse)
            {
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    return reader.ReadToEnd();
                }
            }
        }
        catch (WebException ex)
        {
            Debug.LogError($"WebException occurred: {ex.Message}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Exception occurred: {ex.Message}");
        }

        return null;
    }
}