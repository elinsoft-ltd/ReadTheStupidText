using DinoReader.Core;

namespace DinoReader.Tests;

/// <summary>Slice 826 part B1/B2/B3: the Dino passcode, typed twice, stored as a salt and a slow hash, gone after a reinstall. Pure Core logic, so it runs on any OS.</summary>
public sealed class PasscodeTests
{
    private const int FastIterations = 1000;

    private static PasscodeEntry Type(string keys)
    {
        var entry = new PasscodeEntry();
        foreach (char key in keys)
        {
            entry.Press(key);
        }

        return entry;
    }

    [Fact]
    public void Four_numbers_typed_twice_make_the_passcode()
    {
        PasscodeEntry entry = Type("1234");

        Assert.Equal(PasscodeStep.Again, entry.Step);
        Assert.Equal(0, entry.Typed);
        Assert.Null(entry.Value);

        foreach (char key in "1234")
        {
            entry.Press(key);
        }

        Assert.Equal(PasscodeStep.Saved, entry.Step);
        Assert.Equal("1234", entry.Value);
        Assert.Equal(4, entry.Typed);
    }

    [Fact]
    public void A_mismatch_starts_again_and_says_so_until_the_next_number()
    {
        PasscodeEntry entry = Type("1234" + "1235");

        Assert.Equal(PasscodeStep.First, entry.Step);
        Assert.True(entry.Mismatched);
        Assert.Equal(0, entry.Typed);
        Assert.Null(entry.Value);

        entry.Press('9');
        Assert.False(entry.Mismatched);
        Assert.Equal(1, entry.Typed);
    }

    [Fact]
    public void After_a_mismatch_a_new_pair_still_works()
    {
        PasscodeEntry entry = Type("1234" + "1235" + "4321" + "4321");

        Assert.Equal(PasscodeStep.Saved, entry.Step);
        Assert.Equal("4321", entry.Value);
    }

    [Fact]
    public void Delete_takes_the_last_number_back_and_does_nothing_when_empty_or_saved()
    {
        PasscodeEntry entry = Type("12");
        entry.Delete();
        Assert.Equal(1, entry.Typed);
        entry.Delete();
        entry.Delete();
        Assert.Equal(0, entry.Typed);

        PasscodeEntry saved = Type("11112222".Replace("2", "1"));
        saved.Delete();
        saved.Press('5');
        Assert.Equal(PasscodeStep.Saved, saved.Step);
        Assert.Equal("1111", saved.Value);
        Assert.Equal(4, saved.Typed);
    }

    [Theory]
    [InlineData('a')]
    [InlineData(' ')]
    [InlineData('٣')] // the pad hands over 0-9 only; a shown digit of another script is turned to 0-9 by the pad, never stored
    public void Only_the_ten_digits_are_taken(char key)
    {
        PasscodeEntry entry = Type(key.ToString());

        Assert.Equal(0, entry.Typed);
    }

    [Fact]
    public void The_entry_never_prints_the_numbers()
    {
        PasscodeEntry entry = Type("4711");

        Assert.DoesNotContain("4711", entry.ToString());
        Assert.DoesNotContain("4", entry.ToString());
    }

    [Fact]
    public void The_stored_value_is_a_salt_and_a_slow_hash_never_the_numbers()
    {
        string stored = Passcode.Make("2468", FastIterations);

        Assert.DoesNotContain("2468", stored);
        string[] parts = stored.Split('$');
        Assert.Equal(5, parts.Length);
        Assert.Equal("v1", parts[0]);
        Assert.Equal("sha256", parts[1]);
        Assert.Equal(FastIterations.ToString(), parts[2]);
        Assert.Equal(Passcode.SaltBytes, Convert.FromBase64String(parts[3]).Length);
        Assert.Equal(Passcode.HashBytes, Convert.FromBase64String(parts[4]).Length);
    }

    [Fact]
    public void The_real_cost_is_a_slow_hash()
    {
        Assert.True(Passcode.Iterations >= 100_000);
    }

    [Fact]
    public void Two_makes_of_the_same_numbers_differ_because_of_the_salt()
    {
        Assert.NotEqual(Passcode.Make("2468", FastIterations), Passcode.Make("2468", FastIterations));
    }

    [Fact]
    public void Verify_accepts_the_same_numbers_and_refuses_others()
    {
        string stored = Passcode.Make("2468", FastIterations);

        Assert.True(Passcode.Verify(stored, "2468"));
        Assert.False(Passcode.Verify(stored, "2469"));
        Assert.False(Passcode.Verify(stored, "246"));
        Assert.False(Passcode.Verify(stored, string.Empty));
    }

    [Theory]
    [InlineData("")]
    [InlineData("2468")]
    [InlineData("v1$sha256$x$AAAA$AAAA")]
    [InlineData("v1$sha256$1000$not base 64$AAAA")]
    [InlineData("v1$sha256$999999999999$AAAA$AAAA")]
    [InlineData("v9$sha256$1000$AAAA$AAAA")]
    public void A_damaged_stored_value_never_opens_and_never_throws(string stored)
    {
        Assert.False(Passcode.Verify(stored, "2468"));
    }

    [Theory]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("12a4")]
    [InlineData("")]
    public void Only_four_numbers_can_be_made(string digits)
    {
        Assert.Throws<ArgumentException>(() => Passcode.Make(digits, FastIterations));
        Assert.False(Passcode.IsValid(digits));
    }

    [Fact]
    public void The_vault_keeps_only_the_hash_and_verifies_it()
    {
        var secrets = new MemorySecrets();
        var vault = new PasscodeVault(secrets);

        Assert.False(vault.ExistsAsync().Result);
        vault.SaveAsync("1357", FastIterations).GetAwaiter().GetResult();

        Assert.True(vault.ExistsAsync().Result);
        Assert.True(vault.VerifyAsync("1357").Result);
        Assert.False(vault.VerifyAsync("1358").Result);
        Assert.Equal([PasscodeKeys.Hash], secrets.Values.Keys.ToArray());
        Assert.All(secrets.Values.Values, value => Assert.DoesNotContain("1357", value));
    }

    [Fact]
    public void Clearing_removes_the_hash_and_the_try_count()
    {
        var secrets = new MemorySecrets();
        secrets.Values[PasscodeKeys.Hash] = Passcode.Make("1357", FastIterations);
        secrets.Values[PasscodeKeys.Tries] = "v1|3|0|0|0";
        secrets.Values["some.other.key"] = "kept";

        new PasscodeVault(secrets).ClearAsync().GetAwaiter().GetResult();

        Assert.Equal(["some.other.key"], secrets.Values.Keys.ToArray());
    }

    [Fact]
    public void A_store_that_cannot_be_read_counts_as_no_passcode()
    {
        var vault = new PasscodeVault(new MemorySecrets { ThrowOnRead = true });

        Assert.False(vault.ExistsAsync().Result);
        Assert.False(vault.VerifyAsync("1357").Result);
    }

    [Fact]
    public void A_fresh_install_clears_the_lock_entries_once_and_nothing_else()
    {
        var secrets = new MemorySecrets();
        secrets.Values[PasscodeKeys.Hash] = Passcode.Make("1357", FastIterations);
        secrets.Values[PasscodeKeys.Tries] = "v1|2|0|0|0";
        secrets.Values["sonos.proof"] = "kept";
        var mark = new MemoryMark();

        Assert.True(PasscodeFreshInstall.ApplyAsync(mark, secrets).GetAwaiter().GetResult());
        Assert.Equal(["sonos.proof"], secrets.Values.Keys.ToArray());
        Assert.True(mark.IsSet);

        secrets.Values[PasscodeKeys.Hash] = Passcode.Make("2468", FastIterations); // made after the first run: the next start keeps it
        Assert.False(PasscodeFreshInstall.ApplyAsync(mark, secrets).GetAwaiter().GetResult());
        Assert.Contains(PasscodeKeys.Hash, secrets.Values.Keys);
    }

    [Fact]
    public void A_removal_the_store_does_not_finish_is_covered_by_the_empty_tombstone_and_counts_as_no_passcode()
    {
        var secrets = new MemorySecrets { IgnoreRemove = true };
        secrets.Values[PasscodeKeys.Hash] = Passcode.Make("1357", FastIterations);
        var mark = new MemoryMark();

        Assert.True(PasscodeFreshInstall.ApplyAsync(mark, secrets).GetAwaiter().GetResult());
        Assert.True(mark.IsSet);
        Assert.Equal(string.Empty, secrets.Values[PasscodeKeys.Hash]); // the key stayed, but nothing is kept in it
        Assert.False(new PasscodeVault(secrets).ExistsAsync().GetAwaiter().GetResult());
        Assert.False(new PasscodeVault(secrets).VerifyAsync("1357").GetAwaiter().GetResult());
    }

    [Fact]
    public void A_tombstone_that_cannot_be_written_and_a_key_that_cannot_be_removed_is_not_erased_and_sets_no_mark()
    {
        var mark = new MemoryMark();
        var secrets = new MemorySecrets { IgnoreRemove = true, ThrowOnWrite = true };
        secrets.Values[PasscodeKeys.Hash] = Passcode.Make("1357", FastIterations);

        Assert.False(PasscodeErase.AskAsync(secrets, PasscodeKeys.Hash).GetAwaiter().GetResult());
        Assert.False(PasscodeFreshInstall.ApplyAsync(mark, secrets).GetAwaiter().GetResult());
        Assert.False(mark.IsSet); // tried again at the next start
        Assert.True(new PasscodeVault(secrets).ExistsAsync().GetAwaiter().GetResult());
    }

    [Fact]
    public void A_passcode_made_after_a_clean_up_that_failed_is_not_wiped_at_the_next_start()
    {
        var secrets = new MemorySecrets { IgnoreRemove = true, ThrowOnWrite = true };
        secrets.Values[PasscodeKeys.Hash] = Passcode.Make("1357", FastIterations);
        var mark = new MemoryMark();
        Assert.False(PasscodeFreshInstall.ApplyAsync(mark, secrets).GetAwaiter().GetResult()); // the first start could not clean up

        secrets.ThrowOnWrite = false;
        secrets.IgnoreRemove = false;
        var vault = new PasscodeVault(secrets);
        vault.SaveAsync("2468", FastIterations).GetAwaiter().GetResult(); // the grown-up makes a passcode
        PasscodeFreshInstall.AfterSave(mark);

        Assert.False(PasscodeFreshInstall.ApplyAsync(mark, secrets).GetAwaiter().GetResult());
        Assert.True(vault.VerifyAsync("2468").GetAwaiter().GetResult());
        Assert.Contains("AfterSave(new PreferencesMark())", File.ReadAllText(Path.Combine(DinoReader.BookBuilder.StarterBuilder.RepoRoot(), "src", "Dino", "DinoReader.App", "Lock", "PasscodeStore.cs")));
    }

    [Fact]
    public void A_failed_write_keeps_the_old_passcode_and_its_wait()
    {
        var secrets = new MemorySecrets();
        var vault = new PasscodeVault(secrets);
        vault.SaveAsync("1357", FastIterations).GetAwaiter().GetResult();
        secrets.Values[PasscodeKeys.Tries] = PasscodeTriesState.Write(new PasscodeTriesState(5, true, 1, 1));
        secrets.ThrowOnWrite = true;

        Assert.ThrowsAny<Exception>(() => vault.SaveAsync("2468", FastIterations).GetAwaiter().GetResult());

        secrets.ThrowOnWrite = false;
        Assert.True(vault.VerifyAsync("1357").GetAwaiter().GetResult());
        Assert.Contains(PasscodeKeys.Tries, secrets.Values.Keys);
    }

    [Fact]
    public void A_new_passcode_forgets_the_wrong_tries_of_the_old_one()
    {
        var secrets = new MemorySecrets();
        var vault = new PasscodeVault(secrets);
        vault.SaveAsync("1357", FastIterations).GetAwaiter().GetResult();
        secrets.Values[PasscodeKeys.Tries] = PasscodeTriesState.Write(new PasscodeTriesState(3, false, 0, 0));

        vault.SaveAsync("2468", FastIterations).GetAwaiter().GetResult();

        Assert.True(vault.VerifyAsync("2468").GetAwaiter().GetResult());
        Assert.DoesNotContain(PasscodeKeys.Tries, secrets.Values.Keys);
    }

    [Fact]
    public void The_first_run_mark_is_a_preference_an_uninstall_clears_not_a_secret()
    {
        Assert.StartsWith("dino.", PasscodeFreshInstall.MarkKey);
        Assert.NotEqual(PasscodeKeys.Hash, PasscodeFreshInstall.MarkKey);
    }

    internal sealed class MemoryMark : IInstallMark
    {
        public bool IsSet { get; private set; }

        public void Set() => IsSet = true;
    }
}

/// <summary>An in-memory <see cref="IPasscodeSecrets"/> for the passcode tests.</summary>
internal sealed class MemorySecrets : IPasscodeSecrets
{
    public Dictionary<string, string> Values { get; } = [];

    public bool ThrowOnRead { get; set; }

    public bool ThrowOnWrite { get; set; }

    /// <summary>The store answers a removal with false and keeps the value, as a busy Keychain item does.</summary>
    public bool IgnoreRemove { get; set; }

    public Task<string?> GetAsync(string key) => ThrowOnRead ? throw new InvalidOperationException("keystore") : Task.FromResult(Values.GetValueOrDefault(key));

    public Task SetAsync(string key, string value)
    {
        if (ThrowOnWrite)
        {
            throw new InvalidOperationException("keystore");
        }

        Values[key] = value;
        return Task.CompletedTask;
    }

    public void Remove(string key)
    {
        if (!IgnoreRemove)
        {
            Values.Remove(key);
        }
    }
}
