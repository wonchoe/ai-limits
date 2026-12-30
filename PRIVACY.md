# AI Limits Meter privacy policy

AI Limits Meter displays usage limits and reset times for supported AI command-line tools. The widget does not require a separate publisher account. It has no telemetry or advertising, and the widget publisher does not receive your account information or usage results.

## Information the app uses

The app looks for supported Windows command-line tools and signed-in accounts under your Windows user profile. If your default Windows Subsystem for Linux (WSL) distribution is running and can run the helper scripts, the app also searches for supported accounts in that distribution. The helpers ask the installed tools for usage information and may examine local account metadata or tool logs. This can include account identifiers, email addresses, plan names, usage percentages and reset times. The app uses these details to match duplicate logins and show the usage for each account.

## Where information stays

The app stores its settings, the most recent results and the Windows helper cache in the app's local Windows storage under your user profile. The optional WSL helpers keep their cache in `~/.cache/ai-limits` in your distribution. These files stay on your device and are accessible to people and processes that can access your Windows or WSL user account.

## Provider sign-in and requests

An installed tool can communicate with its service to retrieve usage or sign you in. If you choose **Connect an account**, the provider's tool may open its own sign-in page. The provider handles the login and processes the information it receives according to its own privacy policy. The widget does not ask you to enter a password into the widget.

## Your choices

You can choose which providers to sign in to and quit the widget from its tray menu to stop refreshes. Uninstalling the Store app removes its Windows app data. You can clear the optional WSL helper cache separately. The providers' CLI accounts, configuration folders and any short commands you created are managed separately.

For privacy questions and support, use the [project’s GitHub issues](https://github.com/wonchoe/ai-limits/issues). Public issues are visible to other people. Please omit email addresses, sign-in details and logs that contain account information.
