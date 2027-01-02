#if UNITY_EDITOR
using System;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;

namespace Neokteo.EditorTools
{
    /// <summary>
    /// "링크가 있는 모든 사용자: 뷰어"로 공유한 구글 시트의 탭을 CSV로 받는다 (로그인·API 키 없음).
    /// 주소: https://docs.google.com/spreadsheets/d/{시트ID}/export?format=csv&amp;gid={탭ID}
    /// Unity에 의존하지 않는다.
    /// </summary>
    public static class GoogleSheetLink
    {
        static readonly Regex IdPattern = new Regex(@"/spreadsheets/d/([a-zA-Z0-9_-]{20,})");
        static readonly Regex GidPattern = new Regex(@"[#?&]gid=(\d+)");

        /// <summary>시트 주소(또는 ID 자체)에서 시트 ID를 꺼낸다. 못 찾으면 null</summary>
        public static string ParseSheetId(string text)
        {
            text = (text ?? "").Trim();
            var m = IdPattern.Match(text);
            if (m.Success) return m.Groups[1].Value;
            return Regex.IsMatch(text, @"^[a-zA-Z0-9_-]{20,}$") ? text : null;
        }

        /// <summary>탭 주소(…#gid=123) 또는 숫자 자체에서 탭 ID를 꺼낸다. 못 찾으면 null</summary>
        public static string ParseGid(string text)
        {
            text = (text ?? "").Trim();
            var m = GidPattern.Match(text);
            if (m.Success) return m.Groups[1].Value;
            return Regex.IsMatch(text, @"^\d+$") ? text : null;
        }

        public static string CsvUrl(string sheetId, string gid)
        {
            return $"https://docs.google.com/spreadsheets/d/{sheetId}/export?format=csv&gid={gid}";
        }

        public static string EditUrl(string sheetId, string gid = null)
        {
            return $"https://docs.google.com/spreadsheets/d/{sheetId}/edit" + (string.IsNullOrEmpty(gid) ? "" : $"#gid={gid}");
        }

        /// <summary>
        /// 받은 내용이 CSV가 아니면 그 이유를 돌려준다 (공유가 안 돼 로그인 화면이 온 경우 등). CSV면 null.
        /// </summary>
        public static string CheckCsv(int status, string contentType, string body)
        {
            if (status == 401 || status == 403)
                return "볼 권한이 없다. 공유를 \"링크가 있는 모든 사용자: 뷰어\"로 바꿔 주세요.";
            if (status == 404 || status == 400)
                return "시트나 탭을 찾지 못했다. 시트 주소와 탭 ID(gid)를 확인해 주세요.";
            if (status < 200 || status >= 300)
                return $"받기 실패 (HTTP {status})";
            string head = (body ?? "").TrimStart('﻿', ' ', '\r', '\n');
            if ((contentType ?? "").IndexOf("html", StringComparison.OrdinalIgnoreCase) >= 0
                || head.StartsWith("<", StringComparison.Ordinal))
                return "CSV 대신 웹페이지가 왔다. 공유를 \"링크가 있는 모든 사용자: 뷰어\"로 바꿔 주세요.";
            if (head.Length == 0)
                return "탭이 비어 있다.";
            return null;
        }

        /// <summary>탭 하나를 받는다. 성공하면 CSV 글, 실패하면 error에 이유를 담고 null</summary>
        public static string Download(string sheetId, string gid, out string error, int timeoutSeconds = 20)
        {
            error = null;
            try
            {
                using (var client = new HttpClient { Timeout = TimeSpan.FromSeconds(timeoutSeconds) })
                using (var response = client.GetAsync(CsvUrl(sheetId, gid)).GetAwaiter().GetResult())
                {
                    var bytes = response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                    string body = Encoding.UTF8.GetString(bytes);
                    error = CheckCsv((int)response.StatusCode, response.Content.Headers.ContentType?.MediaType, body);
                    return error == null ? body : null;
                }
            }
            catch (Exception e) when (e is HttpRequestException || e is System.Threading.Tasks.TaskCanceledException || e is System.IO.IOException)
            {
                error = "인터넷 연결 또는 응답 시간 초과: " + e.Message;
                return null;
            }
        }
    }
}
#endif
