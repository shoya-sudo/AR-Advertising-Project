using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
// ユーザー情報を定義し、管理するスクリプト
[System.Serializable]
public class User
{
    public bool isSetupComplete = false;
    public bool isMale;
    public int birthYear;
    public int age;
    public string residence;
    public string mood;

    public void SaveUserData(User user){
        string jsonstr = JsonUtility.ToJson(user);
        string path = Path.Combine(Application.persistentDataPath, "savedata.json");

        File.WriteAllText(path, jsonstr);
    }

    public User LoadUserData(){
        string path = Path.Combine(Application.persistentDataPath, "savedata.json");

        if (File.Exists(path)){
            string datastr = File.ReadAllText(path);
            return JsonUtility.FromJson<User>(datastr);
        }

        return null;
    }
}


// Android上でファイルの読み書きを行うためには、Application.persistentDataPathを使用するのが一般的です。このパスは、アプリのデータを保存するためのディレクトリを指し、ユーザーやアプリのアンインストールによってのみ削除されます。
// StreamWriterとStreamReaderの代わりにFile.WriteAllTextとFile.ReadAllTextメソッドを使用しています。これらのメソッドはより簡潔で、ファイルのオープンとクローズを自動で管理します。

// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using System.IO;

// [System.Serializable]
// public class User
// {
//     public bool isSetupComplete = false;
//     public bool isMale;
//     public int age;
//     public string residence;
//     public string mood;

//     public void SaveUserData(User user){
//         StreamWriter writer;
//         string jsonstr = JsonUtility.ToJson (user);

//         writer = new StreamWriter(Application.dataPath + "/savedata.json", false);
//         writer.Write (jsonstr);
//         writer.Flush ();
//         writer.Close ();
//     }

//     public User LoadUserData(){
//         string datastr = "";
//         StreamReader reader;

//         reader = new StreamReader (Application.dataPath + "/savedata.json");
//         datastr = reader.ReadToEnd ();
//         reader.Close ();

//         return JsonUtility.FromJson<User> (datastr);
//     }

// }
