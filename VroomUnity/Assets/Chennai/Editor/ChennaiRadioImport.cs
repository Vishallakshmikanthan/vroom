using UnityEditor;
using UnityEngine;

sealed class ChennaiRadioImport:AssetPostprocessor {
    void OnPreprocessAudio(){
        if(!assetPath.StartsWith("Assets/Chennai/Resources/Meter/"))return;
        var importer=(AudioImporter)assetImporter;
        var settings=importer.defaultSampleSettings;
        settings.loadType=assetPath.EndsWith(".ogg")?AudioClipLoadType.Streaming:AudioClipLoadType.CompressedInMemory;
        settings.compressionFormat=AudioCompressionFormat.Vorbis;
        settings.quality=.68f;
        importer.defaultSampleSettings=settings;
    }
}
