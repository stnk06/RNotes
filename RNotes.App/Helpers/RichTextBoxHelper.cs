using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RNotes.App.Helpers
{

    public static class RichTextBoxHelper
    {
        public static readonly DependencyProperty RtfContentProperty =
            DependencyProperty.RegisterAttached(
                "RtfContent",
                typeof(string),
                typeof(RichTextBoxHelper),
                new FrameworkPropertyMetadata(
                    string.Empty, 
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, 
                    OnRtfContentChanged)); 

        public static string GetRtfContent(DependencyObject obj)
        {
            return (string)obj.GetValue(RtfContentProperty);
        }

        public static void SetRtfContent(DependencyObject obj, string value)
        {
            obj.SetValue(RtfContentProperty, value);
        }

        private static void OnRtfContentChanged(DependencyObject obj, DependencyPropertyChangedEventArgs e)
        {
            if (obj is not RichTextBox rtb)
            {
                return;
            }

            string rtf = e.NewValue as string ?? string.Empty;

            string currentRtf = GetRtfFromDocument(rtb.Document);
            if (currentRtf == rtf)
            {

            }
            else
            {
                try
                {
                    var textRange = new TextRange(rtb.Document.ContentStart, rtb.Document.ContentEnd);
                    if (string.IsNullOrEmpty(rtf))
                    {
                        textRange.Text = "";
                    }
                    else
                    {
                        using (var rtfMemoryStream = new MemoryStream(Encoding.UTF8.GetBytes(rtf)))
                        {
                            textRange.Load(rtfMemoryStream, DataFormats.Rtf);
                        }
                    }
                }
                catch (Exception)
                {
                    new TextRange(rtb.Document.ContentStart, rtf.Length > 0 ? rtb.Document.ContentEnd : rtb.Document.ContentStart).Text = rtf;
                }
            }

            rtb.TextChanged -= Rtb_TextChanged;
            rtb.TextChanged += Rtb_TextChanged;
        }
        private static void Rtb_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is not RichTextBox rtb)
            {
                return;
            }

            string rtf = GetRtfFromDocument(rtb.Document);

            SetRtfContent(rtb, rtf);
        }

        private static string GetRtfFromDocument(FlowDocument document)
        {
            try
            {
                var textRange = new TextRange(document.ContentStart, document.ContentEnd);

                if (textRange.IsEmpty)
                {
                    return string.Empty;
                }

                using (var rtfMemoryStream = new MemoryStream())
                {
                    textRange.Save(rtfMemoryStream, DataFormats.Rtf);
                    rtfMemoryStream.Seek(0, SeekOrigin.Begin);
                    using (var rtfStreamReader = new StreamReader(rtfMemoryStream))
                    {
                        return rtfStreamReader.ReadToEnd();
                    }
                }
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        public static string RtfToPlainText(string rtf)
        {
            if (string.IsNullOrEmpty(rtf))
            {
                return string.Empty;
            }

            try
            {
                var flowDocument = new FlowDocument();
                var textRange = new TextRange(flowDocument.ContentStart, flowDocument.ContentEnd);

                using (var rtfMemoryStream = new MemoryStream(Encoding.UTF8.GetBytes(rtf)))
                {
                    textRange.Load(rtfMemoryStream, DataFormats.Rtf);
                }

                return textRange.Text;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
    }
}