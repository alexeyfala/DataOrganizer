# Settings of PSScriptAnalyzer for the scripts of build: the default rules, the formatting rules and own rules.
@{
    # Own rules check what the built-in ones do not; PSScriptAnalyzer looks for the module from the current folder.
    CustomRulePath = @('build\PSScriptAnalyzerRules.psm1')
    IncludeDefaultRules = $true

    # PSAvoidUsingWriteHost: the scripts run by hand and show their progress on the console.
    ExcludeRules = @('PSAvoidUsingWriteHost')

    # The style of the scripts: an opening brace on the line of its statement, "} else {", four spaces, no alignment.
    Rules = @{
        PSPlaceOpenBrace = @{
            Enable = $true
            OnSameLine = $true
            NewLineAfter = $true
            IgnoreOneLineBlock = $true
        }
        PSPlaceCloseBrace = @{
            Enable = $true
            NewLineAfter = $false
            IgnoreOneLineBlock = $true
            NoEmptyLineBefore = $false
        }
        PSUseConsistentIndentation = @{
            Enable = $true
            Kind = 'space'
            IndentationSize = 4
            PipelineIndentation = 'IncreaseIndentationForFirstPipeline'
        }
        PSUseConsistentWhitespace = @{
            Enable = $true
            CheckInnerBrace = $true
            CheckOpenBrace = $true
            CheckOpenParen = $true
            CheckOperator = $true
            CheckPipe = $true
            CheckPipeForRedundantWhitespace = $true
            CheckSeparator = $true
            CheckParameter = $true
            IgnoreAssignmentOperatorInsideHashTable = $false
        }
        PSUseCorrectCasing = @{
            Enable = $true
        }

        # Help for every function, not only for exported ones; a string with nothing to expand in single quotes.
        PSProvideCommentHelp = @{
            Enable = $true
            ExportedOnly = $false
        }
        PSAvoidUsingDoubleQuotesForConstantString = @{
            Enable = $true
        }
    }
}
