using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class FileManager
{
    private static FileManager _shared;

    public static FileManager Shared
    {
        get
        {
            if (_shared == null)
            {
                _shared = new FileManager();
            }

            return _shared;
        }
    }

    public static string PersistentDataPath { get; private set; }

    public static void Init()
    {
        PersistentDataPath = Application.persistentDataPath; //Caching it here allows us to use it outside of main thread
    }

    public bool Exists(string path)
    {
        return File.Exists(Path.Combine(PersistentDataPath, path));
    }

    //public void Save(string path, string content)
    //{
    //    Stream fileStream = File.Open(PersistentDataPath + "/" + path, FileMode.Create);
    //    using (var writer = new BinaryWriter(fileStream))
    //    {
    //        writer.Write(content);
    //    }
    //}

    public void Save(string path, byte[] contents, bool forceImmediate = false)
    {
        if (forceImmediate)
        {
            SaveImmediate(path, contents);
        }
        else
        {
            QueueSaveFile(path, contents);
        }
    }

    private static void SaveImmediate(string path, byte[] contents)
    {
        Stream fileStream = File.Open(Path.Combine(PersistentDataPath, path), FileMode.Create);
        using (var writer = new BinaryWriter(fileStream))
        {
            writer.Write(contents);
        }
    }

    //public string Load(string path)
    //{
    //    if (!File.Exists(PersistentDataPath + "/" + path))
    //    {
    //        Debug.LogError("File does not exist " + path);
    //        return null;
    //    }
    //
    //    Stream fileStream = File.OpenRead(PersistentDataPath + "/" + path);
    //    using (var reader = new BinaryReader(fileStream))
    //    {
    //        return reader.ReadString();
    //    }
    //}

    public BinaryReader LoadBinary(string path)
    {
        var persistentPath = Path.Combine(PersistentDataPath, path);
        if (!File.Exists(persistentPath))
        {
            Debug.LogError("File does not exist " + path);
            return null;
        }

        Stream fileStream = File.OpenRead(persistentPath);
        return new BinaryReader(fileStream);
    }

    public byte[] ReadAllBytes(string path)
    {
        var persistentPath = Path.Combine(PersistentDataPath, path);
        if (!File.Exists(persistentPath))
        {
            Debug.LogError("File does not exist " + path);
            return null;
        }

        return File.ReadAllBytes(persistentPath);
    }

    public void Delete(string path)
    {
        var persistentPath = Path.Combine(PersistentDataPath, path);
        if (!File.Exists(persistentPath))
        {
            Debug.LogError("File does not exist " + path);
        }

        File.Delete(persistentPath);
    }



    #region Save file thread
    private static Queue<(string filename, byte[] data)> PendingFilesToSave = new Queue<(string, byte[])>();
    private static System.Threading.Thread CurrentSaveThread;
    private static void SaveThread()
    {
        while (true)
        {
            (string filename, byte[] data) cur;
            lock (PendingFilesToSave)
            {
                if (PendingFilesToSave.Count == 0)
                {
                    CurrentSaveThread = null;
                    return;
                }
                cur = PendingFilesToSave.Dequeue();
            }
            SaveImmediate(cur.filename, cur.data);
        }
    }

    private static void QueueSaveFile(string filename, byte[] data)
    {
        lock (PendingFilesToSave)
        {
            PendingFilesToSave.Enqueue((filename, data));
            if (CurrentSaveThread == null)
            {
                CurrentSaveThread = new System.Threading.Thread(SaveThread);
                CurrentSaveThread.IsBackground = false; //Wait for thread to finish when application is getting closed
                CurrentSaveThread.Name = "FileManager IO Thread";
                CurrentSaveThread.Start();
            }
        }
    }
    #endregion
}