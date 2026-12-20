using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class OptionsModal
    {
        public partial class OptionsBugReportPage : RishElement<NoProps, OptionsBugReportPageState>
        {
            public static string Title => "Report A Bug";
            public static string Icon => SimplifiedIcons.Bug;

            protected override Element Render()
            {
                UIContext context = UIContext.Modal;
                bool isSubmitDisabled = State.value.Length == 0 | State.IsSubmitting;

                //var uploadButton = Div.Create(
                //                    className: new ClassName { "absolute-fill", "mx-2", "flex-row", "align-items-center", "justify-content-end" },
                //                    children: SmallButton.Create(
                //                                context: context,
                //                                soundType: ButtonType.Unassigned,
                //                                label: "Upload",
                //                                action: OnClickUploadButton));

                var submitButton = LargeButton.Create(
                    className: "w-100",
                    soundType: ButtonType.Unassigned,
                    label: State.IsSubmitting ? "Submitting..." : "Submit",
                    disabled: isSubmitDisabled,
                    action: OnClickSubmitButton);

                return VStack.Create(gap: 2, children: new Children
                {
                    H6.Create(text: "Please provide a detailed description of the encountered bug and how to reproduce it."),

                    TextArea.Create(
                        className: "settings-text-area",
                        value: State.value,
                        maxLength: 4096,
                        onChange: OnChange,
                        disabled: State.IsSubmitting),

                    //TextInput.Create(
                    //    displayValue: "Attach a screenshot",
                    //    disabled: true,
                    //    children: uploadButton),

                    submitButton
                });
            }

            private void OnChange(string v) => SetValue((RishString)v);

            private void OnClickSubmitButton()
            {
                SetIsSubmitting(true);
                BugReporter.ReportBug(State.value.ToString(), true, true, BugReportCallback);
            }

            private void BugReportCallback(bool success, string bugReportId, string error)
            {
                SetIsSubmitting(false);

                if (!string.IsNullOrWhiteSpace(error))
                {
                    Log.Error("Bug report error: " + error);
                }

                if (success)
                {
                    string message;
                    if (!string.IsNullOrWhiteSpace(error))
                    {
                        message = @$"Thank you for helping us make BitCraft better!
We will review this bug report and reach out to you if we have any firther questions. Unfortunately there was a problem uploading one or more supporting files. Please consider sending us your log file located in '{{0}}'.
You can use report ID {{1}} in your communications with us to reference this issue|~{Application.consoleLogPath}|~{bugReportId.ToUpper()}";
                    }
                    else
                    {
                        message = @$"Thank you for helping us make BitCraft better!
We will review this bug report and reach out to you if we have any firther questions. In the meantime feel free to reach out to us if there's anything we can do to help. 
You can use report ID {{0}} in your communications with us to reference this issue|~{bugReportId.ToUpper()}";
                    }
                    using (ManagedContext.New())
                    {
                        UIState.ShowTakeover(new SimpleTakeover
                        {
                            title = "Bug report submitted",
                            message = message,
                            submitText = "OK",
                        });
                    }
                }
                else
                {
                    using (ManagedContext.New())
                    {
                        UIState.ShowTakeover(new SimpleTakeover
                        {
                            title = "Failed to submit bug report",
                            message = @$"Something went wrong and your bug report couldn't be submitted.
Please consider sending us your log file located in '{{0}}'.
|~{Application.consoleLogPath}",
                            submitText = "OK",
                        });
                    }
                }
            }

            //private void OnClickUploadButton()
            //{
            //    Debug.LogError($"OptionsBugReportPage.OnClickUploadButton() : Not implemented yet.");
            //}
        }
    }

    [RishValueType]
    public struct OptionsBugReportPageState
    {
        public RishString value;
        public bool IsSubmitting;
    }
}