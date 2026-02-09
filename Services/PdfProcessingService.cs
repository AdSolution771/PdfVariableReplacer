using iText.Kernel.Pdf;
using iText.Kernel.Font;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Geom;
using iText.Forms;
using iText.Forms.Fields;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Linq;

namespace PdfVariableReplacer.Services
{
    public class PdfProcessingService
    {
        public List<string> ExtractPlaceholders(byte[] pdfBytes)
        {
            var placeholders = new HashSet<string>();
            using (var memoryStream = new MemoryStream(pdfBytes))
            using (var reader = new PdfReader(memoryStream))
            using (var pdfDoc = new PdfDocument(reader))
            {
                // 1. Regex Text Placeholders
                var regex = new Regex(@"\{\{(.*?)\}\}");
                for (int i = 1; i <= pdfDoc.GetNumberOfPages(); i++)
                {
                    var page = pdfDoc.GetPage(i);
                    var text = PdfTextExtractor.GetTextFromPage(page);
                    
                    var matches = regex.Matches(text);
                    foreach (Match match in matches)
                    {
                        placeholders.Add(match.Value); 
                    }
                }

                // 2. AcroForm Fields
                var form = PdfAcroForm.GetAcroForm(pdfDoc, false);
                if (form != null)
                {
                    foreach (var fieldEntry in form.GetAllFormFields())
                    {
                        // Add the field name directly (e.g., "EmployeeName")
                        placeholders.Add(fieldEntry.Key);
                    }
                }
            }
            return placeholders.ToList();
        }

        public byte[] ReplaceVariables(byte[] pdfBytes, Dictionary<string, string> replacements)
        {
            using (var inputStream = new MemoryStream(pdfBytes))
            using (var outputStream = new MemoryStream())
            using (var reader = new PdfReader(inputStream))
            using (var writer = new PdfWriter(outputStream))
            using (var pdfDoc = new PdfDocument(reader, writer))
            {
                // 0. AcroForm Filling (for Adobe Acrobat Fields)
                var form = PdfAcroForm.GetAcroForm(pdfDoc, false);
                if (form != null)
                {
                    foreach (var replacement in replacements)
                    {
                        var field = form.GetField(replacement.Key);
                        if (field != null)
                        {
                            field.SetValue(replacement.Value ?? "");
                        }
                    }
                    form.FlattenFields(); // Make fields permanent
                }

                // 1. Scan Phase: Find all relevant locations BEFORE modifying anything (Text Regex)
                // We need to map: Key -> list of (PageNum, Rect)
                var matches = new List<ReplacementMatch>();
                var regex = new Regex(@"\{\{(.*?)\}\}");
                
                for (int i = 1; i <= pdfDoc.GetNumberOfPages(); i++)
                {
                    var page = pdfDoc.GetPage(i);
                    var strategy = new RegexMatchStrategy(regex);
                    var processor = new PdfCanvasProcessor(strategy);
                    processor.ProcessPageContent(page);
                    
                    foreach (var match in strategy.Matches)
                    {
                        var fullKey = match.Text; // e.g. {{Name}}
                        if (replacements.ContainsKey(fullKey))
                        {
                            matches.Add(new ReplacementMatch 
                            { 
                                PageNum = i, 
                                Rect = match.GetBoundingBox(),
                                Key = fullKey,
                                Value = replacements[fullKey]
                            });
                        }
                    }
                }

                // 2. Replace Phase: Modify the PDF (Text Regex)
                var matchesByPage = matches.GroupBy(m => m.PageNum);

                foreach (var group in matchesByPage)
                {
                    var page = pdfDoc.GetPage(group.Key);
                    var canvas = new PdfCanvas(page);
                    
                    foreach (var m in group)
                    {
                         // Mask
                        canvas.SaveState();
                        canvas.SetFillColor(iText.Kernel.Colors.ColorConstants.WHITE);
                        canvas.Rectangle(m.Rect);
                        canvas.Fill();
                        canvas.RestoreState();

                        // Write
                        try 
                        {
                            var validValue = m.Value ?? "";
                            var font = PdfFontFactory.CreateFont(iText.IO.Font.Constants.StandardFonts.HELVETICA);
                            canvas.BeginText();
                            canvas.SetFontAndSize(font, 12);
                            canvas.MoveText(m.Rect.GetX(), m.Rect.GetY());
                            canvas.ShowText(validValue);
                            canvas.EndText();
                        } 
                        catch { /* Ignore font errors */ }
                    }
                }

                pdfDoc.Close();
                return outputStream.ToArray();
            }
        }
        
        private class ReplacementMatch
        {
            public int PageNum { get; set; }
            public Rectangle Rect { get; set; } = null!;
            public string Key { get; set; } = string.Empty;
            public string Value { get; set; } = string.Empty;
        }

        private class RegexMatchStrategy : IEventListener
        {
            private readonly Regex _regex;
            public List<ExtractedMatch> Matches = new();

            public RegexMatchStrategy(Regex regex)
            {
                _regex = regex;
            }

            public void EventOccurred(iText.Kernel.Pdf.Canvas.Parser.Data.IEventData data, iText.Kernel.Pdf.Canvas.Parser.EventType type)
            {
                if (type == iText.Kernel.Pdf.Canvas.Parser.EventType.RENDER_TEXT) 
                {
                    var renderInfo = (iText.Kernel.Pdf.Canvas.Parser.Data.TextRenderInfo)data;
                    var text = renderInfo.GetText();
                    
                    var regexMatches = _regex.Matches(text);
                    foreach (Match m in regexMatches)
                    {
                        var charInfos = renderInfo.GetCharacterRenderInfos();
                        int startIdx = m.Index;
                        int len = m.Length;
                        
                        if (startIdx + len <= charInfos.Count)
                        {
                            float minX = float.MaxValue, minY = float.MaxValue;
                            float maxX = float.MinValue, maxY = float.MinValue;
                            
                            for (int k = startIdx; k < startIdx + len; k++)
                            {
                                var c = charInfos[k];
                                var descent = c.GetDescentLine();
                                var ascent = c.GetAscentLine();
                                
                                var s = descent.GetStartPoint();
                                var e = ascent.GetEndPoint();
                                
                                minX = System.Math.Min(minX, s.Get(0));
                                minY = System.Math.Min(minY, s.Get(1));
                                maxX = System.Math.Max(maxX, descent.GetEndPoint().Get(0));
                                maxY = System.Math.Max(maxY, e.Get(1));
                            }
                            
                            Matches.Add(new ExtractedMatch 
                            {
                                Text = m.Value,
                                Rect = new Rectangle(minX, minY, maxX - minX, maxY - minY)
                            });
                        }
                    }
                }
            }
            
            public ICollection<iText.Kernel.Pdf.Canvas.Parser.EventType> GetSupportedEvents()
            {
                return new List<iText.Kernel.Pdf.Canvas.Parser.EventType> { iText.Kernel.Pdf.Canvas.Parser.EventType.RENDER_TEXT };
            }

            public class ExtractedMatch 
            {
                public string Text { get; set; } = string.Empty;
                public Rectangle Rect { get; set; } = null!;
                public Rectangle GetBoundingBox() => Rect;
            }
        }
    }
}
