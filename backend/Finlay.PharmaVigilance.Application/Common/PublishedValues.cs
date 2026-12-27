using System.Security.Cryptography;
using System.Text;

namespace Finlay.PharmaVigilance.Application.Common;

/// <summary>
/// Keys and passwords that have been written in an example, a test or an old version of this public
/// repository, as SHA-256. They are fine for local work and never outside it.
/// </summary>
public static class PublishedValues
{
    private static readonly HashSet<string> Hashes =
    [
        "2ca43d639cfd8dbb70ca13ee9f815b7e2ea265ab69b91b048d8b93882adc0992",
        "b965dd9d7f45ffd76d961c969428c08ec5504f1020cbd64b74459ec2729812f5",
        "eb107fb9634b4e4347b12a3f71056530ea785e162156071dbdd5846e59b36551",
        "807d6ec67bc286e88c7efe9cb7bc55ad45a97d622fb4d6e4f86cc9daa6c12595",
        "a745ef9917c9b5dd194fd9704cdd290dadd24b9bd22abf1f4a711ffbb73631b7",
        "45d8539ec9c3a31c794b637235c72504fc80543ed8494ca47ef6e257b48bbff0",
        "7643ef7e8742a3327f363921f2d516acabdb8b375be82cc3141a69e4e3bd4d84",
        "b4c27e4edca93caf5cd493b55ffb4db6f2d68ad735858b1a8c3321ed9409ab76",
        "eea9519517049e6052dbc2098158afc68c1bb0ed4df726cde682f1cd9c063c66",
        "fa948ea79c5d65f7ca0f481cd656f92402e037f66d13d5f9ef789bdf24bc053e",
        "0c2823f6faee9eb477c908e2cbd1ceb716b9a8a2f9087551c0ea74310ecfc228",
        "9a7dbf8feaaf2abfc37080b6d29211a7d1a6cbadc69eefcddf93893d912dd1d1",
        "7eb8a186b57034844d042d4a67fc5fe90e2df4bf0734efd2720fc32bfceb79ba",
        "e7cf3ef4f17c3999a94f2c6f612e8a888e5b1026878e4e19398b23bd38ec221a",
        "84983c60f7daadc1cb8698621f802c0d9f9a3c3c295c810748fb048115c186ec",
    ];

    public static bool Contains(string? value) =>
        !string.IsNullOrEmpty(value) && Hashes.Contains(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value))));
}
