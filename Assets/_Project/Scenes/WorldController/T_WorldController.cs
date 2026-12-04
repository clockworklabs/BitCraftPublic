using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEngine;

namespace BitCraft
{
    public class T_WorldController : MonoBehaviour
    {
        public string GlobalServer = "localhost:3000";
        public string GlobalHost = "bitcraft-global";
        public string MapFilesURL = "";

        public string AuthToken;
        private bool _initialized;

        public List<BiomeDefinition> Biomes;

        public static event Action OnInitialized;
        public static T_WorldController Instance { get; set; }

        public int MaxWaitTimeout = 180;

        public void Awake()
        {
            Instance = this;
        }

        public void OnDestroy()
        {
            T_WorldControllerConnection.Disconnect();
        }

        public IEnumerator Start()
        {
            _initialized = false;
            FileManager.Init();

            GlobalWorldMapDownloader.MapFilesURL_Override = MapFilesURL;

            // If we're already connected (e.g. main menu picked World Controller), skip connection and run local init only.
            if (T_WorldControllerConnection.IsConnected && T_WorldControllerConnection.CurrentScene == T_WorldControllerScene.WorldController)
            {
                Debug.Log("World Controller root enabled; already connected.");
                _initialized = true;
                Init();
                yield break;
            }

            T_WorldControllerConnection.Init();

            var elapsed = 0f;
            while (!T_WorldControllerConnection.IsConnected && elapsed < MaxWaitTimeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!T_WorldControllerConnection.IsConnected)
            {
                Debug.LogError($"Failed to connect to {GlobalServer}/{GlobalHost} within {MaxWaitTimeout} seconds.");
                // TODO: show UI, retry button
                yield break;
            }

            Debug.Log("Connected to server, initializing world controller");

            //sanity
            yield return null;
            _initialized = true;

            Init();
        }

        public void Update()
        {
            T_WorldControllerConnection.RunUpdate();
        }

        public void Init()
        {
            if (T_WorldControllerConnection.CurrentScene == null || !T_WorldControllerConnection.CurrentScene.HasRegionSubscriptions)
                return;

            Debug.Log("World Controller Connected");

            //reset for floating origin when scene changes from game -> world controller
            Shader.SetGlobalVector(Shader.PropertyToID("_FloatingOriginOffset"), Vector3.zero);

            CoverageDistribution.Instance = new CoverageDistribution();

            OnInitialized?.Invoke();
        }
    }
}