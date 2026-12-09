// 教学助手 v1.6.0.0 —— ClassIsland 置顶工具条插件：幸运抽签、屏幕批注、自定义快捷方式
using System;
using System.Collections.Generic;
using System.IO;

namespace ClassIsland.Toolbox.Models;

/// <summary>
/// 一摞自定义文案，从文本文件里读，一行一条。
/// </summary>
/// <remarks>
/// <b>为什么是文件而不是设置项：</b>文案是要经常改的东西，一行一条写在 txt 里，
/// 用记事本改完保存就能用，不用在设置页里跟换行较劲。
/// <para/>
/// 文件格式：一行一条；空行忽略；<c>#</c> 开头的行当注释忽略（方便自己写说明）。
/// 文案里可以写 <see cref="NamePlaceholder"/>，抽到谁就替换成谁；
/// 不写占位符时这一条原样显示。
/// <para/>
/// 一条都没有时 <see cref="Pick"/> 直接返回名字本身，行为和没做自定义之前完全一样。
/// </remarks>
public sealed class PhraseBank
{
    /// <summary>文案里代表"抽到的那个人"的占位符。</summary>
    public const string NamePlaceholder = "{name}";

    private readonly string _path;
    private readonly string[] _examples;
    private List<string> _phrases = [];
    private int _lastIndex = -1;

    /// <param name="path">文案文件路径。</param>
    /// <param name="examples">
    /// 文件不存在时写进去的示例（含注释）。注释掉的那几行会告诉用户格式，
    /// 剩下的几行就是能直接用的默认文案。
    /// </param>
    public PhraseBank(string path, string[]? examples = null)
    {
        _path = path;
        _examples = examples ?? [];
        EnsureFile();
        Reload();
    }

    /// <summary>文案文件路径。</summary>
    public string Path => _path;

    /// <summary>当前有几条可用的文案。</summary>
    public int Count => _phrases.Count;

    /// <summary>当前读到的文案（已去掉空行和注释）。</summary>
    public IReadOnlyList<string> Phrases => _phrases;

    /// <summary>
    /// 文件不存在就写一份带示例的模板，返回这次是不是真的新建了。
    /// </summary>
    /// <remarks>
    /// 用户第一次打开设置页/第一次抽人时，插件目录里总是有一条能用的文案，
    /// 不用先猜一个文件名再自己新建。
    /// </remarks>
    public bool EnsureFile()
    {
        try
        {
            if (File.Exists(_path))
            {
                return false;
            }

            var dir = System.IO.Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllLines(_path, _examples);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 写不了就退回"没有文案"，不影响抽人。
            return false;
        }
    }

    /// <summary>
    /// 重新读一遍文件。
    /// </summary>
    /// <remarks>
    /// 文件不存在、读不了都当成"没有文案"处理：随机点名的流程不能因为一个
    /// 打开的记事本没保存就整个断掉。
    /// </remarks>
    public void Reload()
    {
        var phrases = new List<string>();

        try
        {
            if (File.Exists(_path))
            {
                foreach (var raw in File.ReadAllLines(_path))
                {
                    var line = raw.Trim().TrimStart('\uFEFF').Trim();
                    if (line.Length == 0 || line.StartsWith('#'))
                    {
                        continue;
                    }

                    // 文件里用 \n 表示换行，一行就能写完一句多行的话。
                    phrases.Add(line.Replace("\\n", "\n", StringComparison.Ordinal).Trim('\n'));
                }
            }
        }
        catch (IOException)
        {
            // 读不了就用空列表。
        }
        catch (UnauthorizedAccessException)
        {
        }

        _phrases = phrases;
        _lastIndex = -1;
    }

    /// <summary>
    /// 随机挑一条，把 <see cref="NamePlaceholder"/> 换成名字。
    /// </summary>
    /// <remarks>
    /// 连续两次不会挑到同一条（两条以上时）：念完一句马上又重复同一句，看着像没刷新。
    /// 没有文案时返回名字本身。
    /// </remarks>
    public string Pick(string name)
    {
        if (_phrases.Count == 0)
        {
            return name;
        }

        return Fill(_phrases[NextIndex()], name);
    }

    /// <summary>
    /// 随机挑一条，但<b>不</b>把占位符换掉——给需要把名字单独排版的地方用。
    /// </summary>
    /// <remarks>
    /// 屏幕中央那朵云要把名字用大字、其余文字用淡灰小字分开画，
    /// 所以必须知道占位符在哪，不能先拼成一整句。
    /// </remarks>
    public PhraseSample Sample(string name)
    {
        if (_phrases.Count == 0)
        {
            return new PhraseSample(NamePlaceholder, name);
        }

        return new PhraseSample(_phrases[NextIndex()], name);
    }

    /// <summary>挑一条的下标，连续两次不重复（两条以上时）。</summary>
    private int NextIndex()
    {
        if (_phrases.Count == 1)
        {
            return 0;
        }

        var index = Random.Shared.Next(_phrases.Count);
        if (index == _lastIndex)
        {
            index = (index + 1) % _phrases.Count;
        }

        _lastIndex = index;
        return index;
    }

    /// <summary>把一条文案里的占位符换成名字；没有占位符就原样返回。</summary>
    public static string Fill(string phrase, string name) =>
        phrase.Replace(NamePlaceholder, name, StringComparison.Ordinal);
    /// <summary>一条文案模板 + 抽到的名字（模板里还留着占位符）。</summary>
    public readonly record struct PhraseSample(string Template, string Name);
}
