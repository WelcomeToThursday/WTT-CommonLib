#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Comfort.Common;
using EFT;
using EFT.UI;
using SPTushonka.Common.Http;
using UnityEngine;
using UnityEngine.Rendering;
using WTTClientCommonLib.Configuration;
using WTTClientCommonLib.Models;

namespace WTTClientCommonLib.Helpers;

internal static class Utils
{
    private static readonly JsonSerializerOptions ReadJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new Vector3Converter() },
    };
    private static readonly JsonSerializerOptions WriteJsonOptions = new() { Converters = { new Vector3Converter() } };
    private static readonly JsonSerializerOptions IndentedJsonOptions = new(WriteJsonOptions) { WriteIndented = true };

    public static Vector3? GetPlayerPosition()
    {
        var player = Singleton<GameWorld>.Instance?.MainPlayer;
        if (!player)
        {
            ConsoleScreen.Log("Player is null, or you are not ingame.");
            return null;
        }

        return player.Position;
    }

    public static string? GetLocationId()
    {
        if (!Singleton<GameWorld>.Instance)
        {
            ConsoleScreen.Log("Gameworld is null.");
            return null;
        }

        return Singleton<GameWorld>.Instance.LocationId;
    }

    public static T? Get<T>(string url)
    {
        try
        {
            return DeserializeResponse<T>(RequestHandler.GetJson(url), url);
        }
        catch (Exception ex)
        {
            LogHelper.LogError($"Error fetching {url}: {ex.Message}");
            return default;
        }
    }

    public static T? DeserializeResponse<T>(string? json, string url)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            LogHelper.LogError($"Empty response from {url}");
            return default;
        }

        using var document = JsonDocument.Parse(
            json,
            new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }
        );
        var root = document.RootElement;
        if (
            root.ValueKind == JsonValueKind.Null
            || (root.ValueKind == JsonValueKind.Object && (root.TryGetProperty("err", out _) || root.TryGetProperty("error", out _)))
        )
        {
            LogHelper.LogError($"Invalid response from {url}: {json}");
            return default;
        }

        return root.Deserialize<T>(ReadJsonOptions);
    }

    public static string SerializeJson<T>(T value, bool indented = false)
    {
        return JsonSerializer.Serialize(value, indented ? IndentedJsonOptions : WriteJsonOptions);
    }

    private sealed class Vector3Converter : JsonConverter<Vector3>
    {
        public override Vector3 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = JsonSerializer.Deserialize<VectorCoordinates>(ref reader, options);
            return new Vector3
            {
                x = value.X,
                y = value.Y,
                z = value.Z,
            };
        }

        public override void Write(Utf8JsonWriter writer, Vector3 value, JsonSerializerOptions options)
        {
            JsonSerializer.Serialize(writer, new VectorCoordinates(value.x, value.y, value.z), options);
        }

        private readonly record struct VectorCoordinates(
            [property: JsonPropertyName("x")] float X,
            [property: JsonPropertyName("y")] float Y,
            [property: JsonPropertyName("z")] float Z
        );
    }

    // Create and return a basic cube to represent a zone position
    public static GameObject? CreateNewZoneCube(string objectName)
    {
        var position = GetPlayerPosition();
        if (position == null)
        {
            return null;
        }

        var vectorPosition = (Vector3)position;

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var renderer = cube.GetComponent<Renderer>();

        // Thank you Timber for this
        renderer.material.SetOverrideTag("RenderType", "Transparent");
        renderer.material.SetInt(Shader.PropertyToID("_SrcBlend"), (int)BlendMode.SrcAlpha);
        renderer.material.SetInt(Shader.PropertyToID("_DstBlend"), (int)BlendMode.OneMinusSrcAlpha);
        renderer.material.SetInt(Shader.PropertyToID("_ZWrite"), 0);
        renderer.material.DisableKeyword("_ALPHATEST_ON");
        renderer.material.EnableKeyword("_ALPHABLEND_ON");
        renderer.material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        renderer.material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.material.color = ZoneConfigManager.ColorZoneRed;
        cube.GetComponent<Collider>().enabled = false;
        cube.transform.position = new Vector3(vectorPosition.x, vectorPosition.y, vectorPosition.z);
        cube.transform.localScale = new Vector3(1f, 1f, 1f);
        cube.name = objectName;
        return cube;
    }

    // Convert zone list from custom type to type used by the loader
    public static List<CustomQuestZone> ConvertZoneFormat(List<CustomZoneContainer> customZoneContainer, string locationId)
    {
        var convertedZones = new List<CustomQuestZone>();

        customZoneContainer.ForEach(zone =>
        {
            var zoneObject = zone.GameObject;
            var newCustomQuestZone = new CustomQuestZone
            {
                ZoneId = zoneObject.name,
                ZoneName = zoneObject.name,
                ZoneLocation = locationId,
                ZoneType = zone.ZoneType,
                FlareType = zone.FlareZoneType,
                Position = new ZoneTransform(
                    zoneObject.transform.position.x.ToString(),
                    zoneObject.transform.position.y.ToString(),
                    zoneObject.transform.position.z.ToString()
                ),
                Scale = new ZoneTransform(
                    zoneObject.transform.localScale.x.ToString(),
                    zoneObject.transform.localScale.y.ToString(),
                    zoneObject.transform.localScale.z.ToString()
                ),
                Rotation = new ZoneTransform(
                    zoneObject.transform.rotation.x.ToString(),
                    zoneObject.transform.rotation.y.ToString(),
                    zoneObject.transform.rotation.z.ToString(),
                    zoneObject.transform.rotation.w.ToString()
                ),
            };

            if (newCustomQuestZone.ZoneType == "salvage")
            {
                newCustomQuestZone.Salvage = new SalvageConfig
                {
                    RequiredItemTpl = "PUT YOUR REQUIRED ITEM TPL HERE",
                    SalvageTime = 10f,
                    Rewards =
                    [
                        new()
                        {
                            ItemTpl = "PUT YOUR REWARD ITEM HERE",
                            Count = 1,
                            ToQuestInventory = false,
                        },
                    ],
                };
            }
            convertedZones.Add(newCustomQuestZone);
        });
        return convertedZones;
    }
}
