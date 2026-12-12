using Cavern.Format.JSON;

namespace Test.Cavern.QuickEQ.Format.JSON;

/// <summary>
/// Tests the <see cref="JsonFile"/> class.
/// </summary>
[TestClass]
public class JsonFile_Tests {
    /// <summary>
    /// Tests if a file is parsed successfully.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void TestParse() {
        JsonFile parsed = new JsonFile(raw);

        Assert.AreEqual(256, parsed["num"]);
        Assert.AreEqual("dog", ((object[])((JsonFile)parsed["child"])["arr"])[2]);
    }

    /// <summary>
    /// Tests if valid strings are created from <see cref="JsonFile"/>s.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void TestReparse() {
        JsonFile parsed = new JsonFile(raw);
        string asString = parsed.ToString();

        Assert.AreEqual(raw, asString);
    }

    /// <summary>
    /// Tests if object arrays are parsed successfully.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void TestObjectArray() {
        JsonFile parsed = new JsonFile(objectArray);
        object[] objects = (object[])parsed["objects"];

        Assert.AreEqual(3, objects.Length);
        Assert.AreEqual(1, ((JsonFile)objects[0])["id"]);
        Assert.AreEqual("Second", ((JsonFile)objects[1])["name"]);
    }

    /// <summary>
    /// Tests if a value is assigned properly.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void TestValueAssignment() {
        JsonFile data = new JsonFile {
            { "X", true },
            { "Y", "John" }
        };

        data["X"] = false;

        Assert.AreEqual(2, data.Elements.Count);
        Assert.AreEqual(false, data["X"]);
        Assert.AreEqual("John", data["Y"]);
    }

    /// <summary>
    /// Tests if nested arrays are parsed successfully, without the inner array ending the outer one.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void TestNestedArray() {
        JsonFile parsed = new JsonFile(nestedArray);
        object[] rows = (object[])parsed["matrix"];

        Assert.AreEqual(2, rows.Length);
        object[] firstRow = (object[])rows[0];
        Assert.AreEqual(2, firstRow.Length);
        Assert.AreEqual(1, ((JsonFile)firstRow[0])["in"]);
        Assert.AreEqual(2, ((JsonFile)firstRow[1])["out"]);
        object[] secondRow = (object[])rows[1];
        Assert.AreEqual(2, secondRow.Length);
        Assert.AreEqual(2, ((JsonFile)secondRow[0])["in"]);
        Assert.AreEqual(2, ((JsonFile)secondRow[1])["out"]);
        // The keys after the nested array must still be parsed
        Assert.AreEqual("end", parsed["after"]);
    }

    /// <summary>
    /// Tests if a boolean or null that is the last value in an object is parsed correctly despite trailing whitespace.
    /// </summary>
    [TestMethod, Timeout(1000)]
    public void TestTrailingValueWhitespace() {
        JsonFile parsed = new JsonFile(trailingValue);
        Assert.IsNull(((JsonFile)parsed["a"])["null_last"]);
        Assert.IsTrue((bool)((JsonFile)parsed["b"])["bool_last"]);
    }


    /// <summary>
    /// Test JSON for basic operations.
    /// </summary>
    const string raw = "{ \"num\": 256, \"str\": \"te\\\"s,t\", \"child\": { \"float\": 1.34, \"arr\": [ 2, 3.14, \"dog\" ] } }";

    /// <summary>
    /// Test JSON for object array tests.
    /// </summary>
    const string objectArray = "{ \"objects\": [ { \"id\": 1, \"name\": \"First\" }, { \"id\": 2, \"name\": \"Second\" }, { \"id\": 3, \"name\": \"Third\" } ] }";

    /// <summary>
    /// Test JSON for nested array tests.
    /// </summary>
    const string nestedArray = "{ \"matrix\": [ [ { \"in\": 1, \"out\": 1 }, { \"in\": 1, \"out\": 2 } ], [ { \"in\": 2, \"out\": 1 }, { \"in\": 2, \"out\": 2 } ] ], \"after\": \"end\" }";

    /// <summary>
    /// Test JSON for trailing value tests.
    /// </summary>
    const string trailingValue = "{ \"a\": { \"null_last\": null }, \"b\": { \"bool_last\": true } }";
}
